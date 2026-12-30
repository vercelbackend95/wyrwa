python3 portrait.py menu ../../out/p_menu.png $1 $3 & python3 portrait.py face ../../out/p_face.png $2 $3 & wait; python3 -c "
from PIL import Image
a=Image.open('/home/user/w/out/p_menu_bg.png');a=a.resize((720,900),1);b=Image.open('/home/user/w/out/p_face_bg.png').resize((900,900));W=Image.new('RGB',(a.width+900,900));W.paste(a,(0,0));W.paste(b,(a.width,0));W.save('/home/user/w/out/all.png')"
