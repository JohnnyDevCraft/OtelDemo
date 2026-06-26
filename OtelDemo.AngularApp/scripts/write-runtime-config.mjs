import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';

const outputPath = resolve('public/runtime-config.js');

const config = {
  apiBaseUrl: process.env.OTELDEMO_API_BASE_URL || '',
  environment: process.env.OTELDEMO_APP_ENV || 'Local'
};

mkdirSync(dirname(outputPath), { recursive: true });
writeFileSync(
  outputPath,
  `window.__OTELDEMO_CONFIG__ = ${JSON.stringify(config, null, 2)};\n`,
  'utf8'
);
