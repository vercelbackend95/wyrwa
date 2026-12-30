import sys
from PIL import Image
d,o,cols,*n=sys.argv[1:]; cols=int(cols); im=[Image.open(f'{d}/{x}.jpg') for x in n]; w=int(2000/cols); h=int(im[0].height*w/im[0].width); r=-(-len(n)//cols); s=Image.new('RGB',(w*cols,h*r))
for i,x in enumerate(im): s.paste(x.resize((w,h),3),(i%cols*w,i//cols*h))
s.save(o,quality=90)
