# go.sh names... : build, run, render
set -e
bash /tmp/chk/gl/build.sh /tmp/chk/src; cd /tmp/chk/run; dotnet build -c Release -p:Src=/tmp/chk/src 2>&1 | grep -E " error " | sort -u | cut -c1-240 | head -8 || true
dotnet bin/Release/net8.0/run.dll /tmp/chk/out > /tmp/chk/run.log; cd /tmp/chk/gl; TEX=/tmp/chk/src/Assets/Wyrwa/Resources/Art/Fx /tmp/fx/v/bin/python r.py /tmp/chk/img "$@"
/tmp/fx/v/bin/python cs.py /tmp/chk/img /tmp/chk/c.jpg ${COLS:-2} "$@"
