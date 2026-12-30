# rs.sh names [-Hn]: rebuild rig + shaders, render
set -e; G=/home/user/w/Game/Assets/Wyrwa; cd /home/user/w/tools/gl; python3 sh.py $G/Resources/Shaders/Water.shader water & python3 /home/user/w/tools/gl/sh.py $G/Resources/Shaders/AquaBody.shader aqua & cd ../rig; dotnet build -c Release -p:Src=$G 2>&1 | grep -E " error " | sort -u | cut -c1-200 || true; wait
dotnet bin/Release/net10.0/run.dll /home/user/w/out/bin /home/user/w/out/mesh ${RUN:-$(echo "$@" | tr ' ' '\n' | grep -v '^-' | paste -sd,)} >/dev/null; cd ../gl; python3 scene.py "$@"
