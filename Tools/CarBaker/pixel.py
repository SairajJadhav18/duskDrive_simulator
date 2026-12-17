import numpy as np
from PIL import Image
def pixelize(im, px, outline=(22,16,34)):
    a=np.array(im.convert('RGBA')).astype(np.float32)/255
    a[...,:3]*=a[...,3:4]
    small=Image.fromarray((a*255).astype(np.uint8),'RGBA').resize((px,px),Image.BOX)
    s=np.array(small).astype(np.float32)/255
    al=s[...,3]; m=al>0.45
    rgb=np.where(al[...,None]>1e-3, s[...,:3]/np.maximum(al[...,None],1e-3),0)
    rgb=np.clip(np.round(rgb*31)/31,0,1)   # gentle posterize
    out=np.zeros((px,px,4),np.float32); out[m,:3]=rgb[m]; out[m,3]=1
    # 1px outline
    nb=np.zeros_like(m)
    nb[1:]|=m[:-1]; nb[:-1]|=m[1:]; nb[:,1:]|=m[:,:-1]; nb[:,:-1]|=m[:,1:]
    ring=nb&~m
    out[ring,:3]=np.array(outline)/255; out[ring,3]=1
    return Image.fromarray((out*255).astype(np.uint8),'RGBA')
