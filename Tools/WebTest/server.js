// Shows the web version on this computer, because a browser doesn't start Unity games from a folder.
// Run from the project folder:  node Tools/WebTest/server.js
// Another version or another port:  node Tools/WebTest/server.js Builds/itch 8080
const http = require("http"), fs = require("fs"), path = require("path");

const folder = path.resolve(process.argv[2] || "Builds/itch"), port = Number(process.argv[3] || 8123);
const types = { ".html": "text/html; charset=utf-8", ".js": "text/javascript", ".wasm": "application/wasm", ".data": "application/octet-stream", ".png": "image/png", ".json": "application/json" };

http.createServer((request, response) => {
  let name;
  try { name = decodeURIComponent(new URL(request.url, "http://localhost").pathname); } catch { name = "/"; }
  const file = path.join(folder, name.endsWith("/") ? name + "index.html" : name);
  if (!file.startsWith(folder + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
    response.writeHead(404);
    response.end("Not found");
    return;
  }
  // itch.io tells the browser in the same way that a file is packed.
  const packed = file.endsWith(".br"), type = types[path.extname(packed ? file.slice(0, -3) : file)] || "application/octet-stream";
  const headers = { "Content-Type": type, "Content-Length": fs.statSync(file).size, "Cache-Control": "no-store" };
  if (packed) headers["Content-Encoding"] = "br";
  response.writeHead(200, headers);
  fs.createReadStream(file).pipe(response);
}).listen(port, "127.0.0.1", () => console.log(`Open http://localhost:${port} (shows ${folder})`));
