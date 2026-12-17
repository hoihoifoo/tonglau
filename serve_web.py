import http.server
import socketserver
import mimetypes
import os

mimetypes.add_type("application/wasm", ".wasm")
mimetypes.add_type("application/octet-stream", ".data")
mimetypes.add_type("application/javascript", ".js")
mimetypes.add_type("application/javascript", ".framework.js")
mimetypes.add_type("text/css", ".css")

ROOT = os.path.expanduser("~/Projects/TongLau/Builds/web")
os.chdir(ROOT)


class Handler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Embedder-Policy", "require-corp")
        self.send_header("Cross-Origin-Resource-Policy", "cross-origin")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def log_message(self, fmt, *args):
        pass


socketserver.TCPServer.allow_reuse_address = True
with socketserver.TCPServer(("0.0.0.0", 8091), Handler) as httpd:
    print("serving TongLau webgl on 8091")
    httpd.serve_forever()
