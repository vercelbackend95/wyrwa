"""Shows Build/Safari to phones on the same wifi. Only that folder is readable. Ctrl+C or closing the window stops it."""
import http.server, os, socket, sys
ROOT = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Build', 'Safari')); PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8080
TYPES = {'.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.png': 'image/png', '.ico': 'image/x-icon'}
class H(http.server.SimpleHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    def __init__(self, *a, **k): super().__init__(*a, directory=ROOT, **k)
    def guess_type(self, path): return TYPES.get(os.path.splitext(path[:-3] if path.endswith('.gz') else path)[1], 'application/octet-stream')
    def list_directory(self, path): self.send_error(404); return None
    def end_headers(self):
        if self.path.split('?')[0].endswith('.gz'): self.send_header('Content-Encoding', 'gzip')
        self.send_header('Cache-Control', 'no-cache'); super().end_headers()
    def log_message(self, *a): pass
def address():
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    try: s.connect(('192.168.255.255', 9)); return s.getsockname()[0]     # no data is sent, it only picks the wifi address
    except OSError: return '127.0.0.1'
    finally: s.close()
if __name__ == '__main__':
    if hasattr(sys.stdout, 'reconfigure'): sys.stdout.reconfigure(encoding='utf-8')
    if not os.path.isfile(os.path.join(ROOT, 'index.html')): sys.exit('Brak wersji na Safari w Build/Safari.')
    try: srv = http.server.ThreadingHTTPServer((sys.argv[2] if len(sys.argv) > 2 else '0.0.0.0', PORT), H)
    except OSError: sys.exit(f'Port {PORT} jest zajęty. Może gra jest już udostępniona w innym oknie.')
    print(f'\n  Wpisz na iPhonie w Safari:\n\n      http://{address()}:{PORT}\n\n  Telefon musi być w tym samym wifi. Zamknij to okno, żeby przestać udostępniać grę.\n', flush=True)
    try: srv.serve_forever()
    except KeyboardInterrupt: pass
