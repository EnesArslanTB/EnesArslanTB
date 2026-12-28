from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/'; im=Image.new('RGB',(2700,900),(255,0,255))
for i in range(3): a=Image.open(S+f'out/char/g{i}_a.png').resize((900,900)); im.paste(a.convert('RGB'),(i*900,0),a.getchannel(3))
im.save(S+'prev/fk_g.jpg',quality=86)
