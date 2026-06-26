import { spawn } from 'node:child_process';

const port = process.env.PORT || '4200';

const child = spawn(
  process.platform === 'win32' ? 'npx.cmd' : 'npx',
  ['ng', 'serve', '--host', '0.0.0.0', '--port', port],
  {
    stdio: 'inherit',
    shell: false
  }
);

child.on('exit', code => {
  process.exit(code ?? 0);
});
