# colour and strand contrast of the hair in the pictures: old against new
import sys,numpy as np; from PIL import Image; from scipy import ndimage as nd
S='/tmp/claude-0/s/501060920150/scratchpad/yk/'
def st(f,box):
    a=np.asarray(Image.open(S+f).convert('RGB')).astype(float); x0,y0,x1,y1=box; q=a[y0:y1,x0:x1]; l=q@np.array([.3,.59,.11]); hp=l-nd.gaussian_filter(l,3); return q.mean((0,1)).round(0),'lum',l.mean().round(1),'contrast',(hp.std()/l.mean()).round(3),'big',(nd.gaussian_filter(l,3).std()/l.mean()).round(3)
n=sys.argv[1]
# boxes in the 520x560 pictures: [old box],[new box]
B={'front fringe 0':('0',(110,140,180,200),(230,130,300,200)),'three quarter 1':('1',(95,140,170,210),(195,140,280,215)),'side 3':('3',(140,140,190,200),(160,150,215,220)),'side back 3':('3',(300,160,350,280),(360,160,400,260)),'back 5':('5',(330,160,400,300),(260,160,380,320)),'back 6':('6',(320,160,430,320),(190,160,330,330)),'right 4':('4',(20,150,100,260),(60,160,120,280))}
for k,(i,a,b) in B.items(): print(k,'\n   old',*st(f'be_{i}.jpg',a),'\n   new',*st(f'{n}_{i}.jpg',b))
