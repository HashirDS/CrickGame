// Tiny static file server for the game. Run: node serve.js  then open http://localhost:5173
const http = require('http'), fs = require('fs'), path = require('path');
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.svg': 'image/svg+xml' };
http.createServer((req, res) => {
  const url = decodeURIComponent(req.url.split('?')[0]);
  const file = path.normalize(path.join(__dirname, url === '/' ? 'index.html' : url));
  if (!file.startsWith(__dirname + path.sep) || !TYPES[path.extname(file)]) { res.writeHead(404); res.end('Not found'); return; }
  fs.readFile(file, (err, data) => {
    if (err) { res.writeHead(404); res.end('Not found'); return; }
    res.writeHead(200, { 'Content-Type': TYPES[path.extname(file)], 'Cache-Control': 'no-store' });
    res.end(data);
  });
}).listen(5173, '127.0.0.1', () => console.log('Cricket game at http://localhost:5173'));
