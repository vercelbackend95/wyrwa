# Test server: python serwer.py FOLDER PORT [KB per s]. Same addresses as GitHub releases, with resume.
import sys,os,time,re
from http.server import ThreadingHTTPServer,BaseHTTPRequestHandler
D,P=sys.argv[1],int(sys.argv[2]); R=int(sys.argv[3])*1024 if len(sys.argv)>3 else 0
class H(BaseHTTPRequestHandler):
    def log_message(self,*a): pass
    def do_GET(self):
        p=self.path.split('?')[0]
        f='wersja.json' if p.startswith('/latest/download/') else os.path.basename(p)
        f=os.path.join(D,f)
        if not os.path.isfile(f): self.send_error(404); return
        n=os.path.getsize(f); a=0; m=re.match(r'bytes=(\d+)-',self.headers.get('Range',''))
        if m: a=int(m[1]); self.send_response(206); self.send_header('Content-Range',f'bytes {a}-{n-1}/{n}')
        else: self.send_response(200)
        self.send_header('Content-Length',str(n-a)); self.end_headers()
        with open(f,'rb') as h:
            h.seek(a)
            while b:=h.read(65536):
                try: self.wfile.write(b)
                except OSError: return
                if R: time.sleep(65536/R)
ThreadingHTTPServer(('127.0.0.1',P),H).serve_forever()
