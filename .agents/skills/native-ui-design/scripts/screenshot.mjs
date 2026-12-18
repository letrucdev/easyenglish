#!/usr/bin/env node
// Full-page screenshot through headless Chrome and the DevTools Protocol, in real time (animations run).
// Needs Node 22+ (built-in WebSocket) and Chrome; no npm packages.
// Usage: node screenshot.mjs <url or file> <out.png> [--width 1440] [--height 900] [--dark] [--reduced-motion]
//        [--scroll] [--click <css selector>] [--wait <ms after load or click, default 1500>] [--timeout <ms, default 60000>]
//        [--viewport-only] [--hide <css selectors>] [--hide-cookie-banners] [--storage key=value]
// --click and --storage may repeat: clicks run in order, each followed by --wait; storage is set before the page loads.
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const args = process.argv.slice(2);
const flag = (name) => args.includes(`--${name}`);
const opt = (name, fallback) => (args.includes(`--${name}`) ? args[args.indexOf(`--${name}`) + 1] : fallback);
const opts = (name) => args.flatMap((a, i) => (a === `--${name}` ? [args[i + 1]] : []));
const valued = ['--width', '--height', '--click', '--wait', '--timeout', '--hide', '--storage'];
const [target, out] = args.filter((a, i) => !a.startsWith('--') && !valued.includes(args[i - 1]));
// shortcut: common consent-banner hooks only, for screenshots of other sites; add --hide for the rest.
const COOKIE_BANNERS = '#onetrust-consent-sdk, #CybotCookiebotDialog, #usercentrics-root, .fc-consent-root, #truste-consent-track, [id*="cookie" i][role="dialog"], [class*="cookie-banner" i], [class*="consent-banner" i], [aria-label*="cookie" i]';
if (!target || !out) {
  console.error('Usage: node screenshot.mjs <url or file> <out.png> [--width 1440] [--height 900] [--dark] [--reduced-motion] [--scroll] [--click <selector>] [--wait <ms>] [--timeout <ms>] [--viewport-only] [--hide <selectors>] [--hide-cookie-banners] [--storage key=value]');
  process.exit(2);
}
const width = Number(opt('width', 1440));
const height = Number(opt('height', 900));
const wait = Number(opt('wait', 1500));
const url = /^[a-z]+:\/\//i.test(target) ? target : pathToFileURL(resolve(target)).href;
const chrome = process.env.CHROME || ['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/usr/bin/google-chrome', '/usr/bin/chromium']
  .find(existsSync) || 'google-chrome';

const profile = mkdtempSync(join(tmpdir(), 'shot-'));
const browser = spawn(chrome, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--hide-scrollbars', 'about:blank'], { stdio: 'ignore' });
const cleanup = () => { browser.kill(); try { rmSync(profile, { recursive: true, force: true }); } catch {} };
const watchdog = setTimeout(() => { console.error('Timed out'); cleanup(); process.exit(1); }, Number(opt('timeout', 60000)));
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

try {
  let port;
  for (let i = 0; i < 100 && !port; i++) {
    try { port = readFileSync(join(profile, 'DevToolsActivePort'), 'utf8').split('\n')[0]; } catch { await sleep(100); }
  }
  if (!port) throw new Error(`Chrome did not start: ${chrome}`);
  const page = await (await fetch(`http://127.0.0.1:${port}/json/new?about:blank`, { method: 'PUT' })).json();
  const ws = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((r, j) => { ws.onopen = r; ws.onerror = j; });
  let id = 0;
  const pending = new Map();
  const events = [];
  ws.onmessage = ({ data }) => {
    const msg = JSON.parse(data);
    if (msg.id && pending.has(msg.id)) {
      const { r, j } = pending.get(msg.id); pending.delete(msg.id);
      msg.error ? j(new Error(msg.error.message)) : r(msg.result);
    } else if (msg.method) events.push(msg.method);
  };
  const send = (method, params = {}) => new Promise((r, j) => { pending.set(++id, { r, j }); ws.send(JSON.stringify({ id, method, params })); });
  const evaluate = (expression) => send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });

  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: width < 600 });
  await send('Emulation.setEmulatedMedia', { features: [
    { name: 'prefers-color-scheme', value: flag('dark') ? 'dark' : 'light' },
    { name: 'prefers-reduced-motion', value: flag('reduced-motion') ? 'reduce' : 'no-preference' },
  ] });
  const storage = Object.fromEntries(opts('storage').map((kv) => [kv.slice(0, kv.indexOf('=')), kv.slice(kv.indexOf('=') + 1)]));
  if (Object.keys(storage).length) {
    await send('Page.addScriptToEvaluateOnNewDocument', {
      source: `try { for (const [k, v] of Object.entries(${JSON.stringify(storage)})) localStorage.setItem(k, v); } catch {}`,
    });
  }
  await send('Page.navigate', { url });
  while (!events.includes('Page.loadEventFired')) await sleep(50);
  await sleep(wait);
  if (flag('scroll')) {
    // Walk down the page so scroll-triggered reveals run, then return to the top.
    await evaluate(`(async () => { for (let y = 0; y < document.documentElement.scrollHeight; y += innerHeight / 2) {
      scrollTo(0, y); await new Promise(r => setTimeout(r, 250)); } scrollTo(0, 0); })()`);
    await sleep(wait);
  }
  for (const selector of opts('click')) {
    const { result } = await evaluate(`(() => { const el = document.querySelector(${JSON.stringify(selector)}); el?.click(); return !!el; })()`);
    if (!result.value) throw new Error(`No element matches ${selector}`);
    await sleep(wait);
  }
  const hide = [opt('hide'), flag('hide-cookie-banners') && COOKIE_BANNERS].filter(Boolean).join(', ');
  if (hide) {
    await evaluate(`(() => { const s = document.createElement('style');
      s.textContent = ${JSON.stringify(hide)} + '{display:none !important}'; document.head.append(s);
      document.documentElement.style.overflow = document.body.style.overflow = ''; })()`);
    await sleep(200);
  }
  const { cssContentSize } = await send('Page.getLayoutMetrics');
  const { data } = await send('Page.captureScreenshot', flag('viewport-only') ? { format: 'png' } : {
    format: 'png', captureBeyondViewport: true,
    clip: { x: 0, y: 0, width, height: Math.ceil(cssContentSize.height), scale: 1 },
  });
  writeFileSync(resolve(out), Buffer.from(data, 'base64'));
  console.log(resolve(out));
  ws.close();
} catch (e) {
  console.error(e.message);
  process.exitCode = 1;
} finally {
  clearTimeout(watchdog);
  cleanup();
}
