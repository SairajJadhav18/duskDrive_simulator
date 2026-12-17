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


def smooth(im, px, outline=(22,16,34)):
    """Downscale a large render with proper anti-aliasing (premultiplied), keep soft edges,
    and add a soft dark outline so the car still reads against busy roads."""
    big = im.convert('RGBA')
    small = big.convert('RGBa').resize((px, px), Image.LANCZOS).convert('RGBA')
    a = np.array(small).astype(np.float32) / 255
    al = a[..., 3]
    al[al < 0.06] = 0
    a[..., 3] = al
    # gentle contrast lift so flat-shaded faces separate a little more
    rgb = a[..., :3]
    rgb = np.clip((rgb - 0.5) * 1.06 + 0.5, 0, 1)
    a[..., :3] = rgb
    m = al > 0.5
    nb = np.zeros_like(m)
    nb[1:] |= m[:-1]; nb[:-1] |= m[1:]; nb[:, 1:] |= m[:, :-1]; nb[:, :-1] |= m[:, 1:]
    ring = nb & (al < 0.5)
    oc = np.array(outline) / 255
    k = 0.75
    for c in range(3):
        a[..., c] = np.where(ring, oc[c] * k + a[..., c] * al * (1 - k) / np.maximum(al * (1 - k) + k, 1e-3), a[..., c])
    a[..., 3] = np.where(ring, np.maximum(al, k), al)
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGBA')
