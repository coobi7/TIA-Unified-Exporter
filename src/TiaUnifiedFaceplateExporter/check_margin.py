from PIL import Image
img = Image.open('app.ico')
img = img.convert('RGBA')
w, h = img.size
bg = img.getpixel((0,0))
min_x = w
max_x = 0
max_y = 0
for y in range(h):
    for x in range(w):
        if img.getpixel((x,y)) != bg:
            min_x = min(min_x, x)
            max_x = max(max_x, x)
            max_y = max(max_y, y)
print("Size:", w, h)
print("Left margin:", min_x)
print("Right margin:", w - 1 - max_x)
print("Bottom margin:", h - 1 - max_y)
