import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChartConfiguration } from 'chart.js';
import * as L from 'leaflet';
import { BaseChartDirective } from 'ng2-charts';
import { environment } from '../environments/environment';

declare global {
  interface Window {
    __OTELDEMO_CONFIG__?: {
      apiBaseUrl?: string;
      environment?: string;
    };
  }
}

interface TemperatureStatisticsResponse {
  location: LocationResponse;
  zipCode: string;
  forDate: string;
  sourceSummary: SourceSummaryResponse;
  highs: TemperatureSeriesPointResponse[];
  lows: TemperatureSeriesPointResponse[];
  isComplete: boolean;
  expectedYearCount: number;
  actualYearCount: number;
}

interface LocationResponse {
  name: string;
  state: string;
  zipCode: string;
  latitude: number;
  longitude: number;
}

interface SourceSummaryResponse {
  locationSource: string;
  temperatureCacheHitCount: number;
  temperatureExternalFetchCount: number;
  temperatureMissingCount: number;
}

interface TemperatureSeriesPointResponse {
  year: number;
  date: string;
  value: number;
}

@Component({
  selector: 'app-root',
  imports: [FormsModule, BaseChartDirective],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = (window.__OTELDEMO_CONFIG__?.apiBaseUrl ?? environment.apiBaseUrl ?? '').replace(/\/$/, '');
  private map?: L.Map;
  private marker?: L.Marker;

  zipCode = '';
  submitted = false;
  isLoading = false;
  errorMessage = '';
  result?: TemperatureStatisticsResponse;

  readonly chartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false
      },
      tooltip: {
        callbacks: {
          label: context => `${context.formattedValue} F`
        }
      }
    },
    scales: {
      x: {
        grid: {
          display: false
        }
      },
      y: {
        ticks: {
          callback: value => `${value} F`
        }
      }
    }
  };

  get isZipInvalid(): boolean {
    return this.submitted && !/^\d{5}$/.test(this.zipCode.trim());
  }

  get highChartData(): ChartConfiguration<'line'>['data'] {
    return this.toChartData('High temperature', this.result?.highs ?? [], '#0069cc');
  }

  get lowChartData(): ChartConfiguration<'line'>['data'] {
    return this.toChartData('Low temperature', this.result?.lows ?? [], '#2f8d52');
  }

  search(): void {
    this.submitted = true;
    this.errorMessage = '';

    const zipCode = this.zipCode.trim();
    if (!/^\d{5}$/.test(zipCode)) {
      this.result = undefined;
      this.destroyMap();
      return;
    }

    this.isLoading = true;
    const url = `${this.apiBaseUrl}/api/weather/temperature-statistics?zipCode=${encodeURIComponent(zipCode)}`;

    this.http.get<TemperatureStatisticsResponse>(url).subscribe({
      next: response => {
        this.result = response;
        this.isLoading = false;
        setTimeout(() => this.renderMap(response.location), 0);
      },
      error: error => {
        this.result = undefined;
        this.isLoading = false;
        this.destroyMap();
        this.errorMessage = this.toFriendlyError(error);
      }
    });
  }

  ngOnDestroy(): void {
    this.destroyMap();
  }

  private toChartData(label: string, points: TemperatureSeriesPointResponse[], color: string): ChartConfiguration<'line'>['data'] {
    return {
      labels: points.map(point => point.year.toString()),
      datasets: [
        {
          label,
          data: points.map(point => point.value),
          borderColor: color,
          backgroundColor: `${color}24`,
          borderWidth: 3,
          pointRadius: 3,
          pointHoverRadius: 5,
          tension: 0.28,
          fill: true
        }
      ]
    };
  }

  private renderMap(location: LocationResponse): void {
    const element = document.getElementById('location-map');
    if (!element) {
      return;
    }

    if (!this.map) {
      this.map = L.map(element, {
        zoomControl: true,
        scrollWheelZoom: false
      });

      L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
      }).addTo(this.map);
    }

    const latLng = L.latLng(location.latitude, location.longitude);
    this.map.setView(latLng, 10);

    if (this.marker) {
      this.marker.setLatLng(latLng);
    } else {
      this.marker = L.marker(latLng, {
        icon: L.divIcon({
          className: 'weather-map-marker',
          html: '<span></span>',
          iconSize: [34, 34],
          iconAnchor: [17, 17]
        })
      }).addTo(this.map);
    }

    this.marker.bindPopup(`${location.name}, ${location.state}`).openPopup();
    setTimeout(() => this.map?.invalidateSize(), 0);
  }

  private destroyMap(): void {
    this.marker = undefined;
    this.map?.remove();
    this.map = undefined;
  }

  private toFriendlyError(error: unknown): string {
    if (!(error instanceof HttpErrorResponse)) {
      return 'Something unexpected happened while loading temperature history.';
    }

    if (error.status === 400) {
      return 'Enter a valid five digit ZIP code.';
    }

    if (error.status === 404) {
      return 'We could not find a location for that ZIP code.';
    }

    if (error.status === 429) {
      return 'The weather provider is rate limiting requests right now. Give it a moment and try again.';
    }

    if (error.status === 502) {
      return 'The weather provider did not respond successfully. Try again shortly.';
    }

    return 'Temperature history is unavailable right now. Try again shortly.';
  }
}
