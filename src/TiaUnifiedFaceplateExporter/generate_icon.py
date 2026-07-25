from PIL import Image, ImageDraw, ImageFont

# 4x supersampling for flawless edges
scale = 4
base_size = 256
size = base_size * scale # 1024

# The user explicitly wants EXACTLY 2 pixels margin on the final 256x256 icon
margin = 2 * scale # 8 pixels in the 1024x1024 canvas

img = Image.new('RGBA', (size, size), color='#3286FE')

try:
    # Use a huge font size just to get a high-res base text
    font = ImageFont.truetype("C:\\Windows\\Fonts\\arialbd.ttf", 600)
except Exception as e:
    print("Font error:", e)
    font = ImageFont.load_default()

def get_cropped_text(text, fill):
    # Render text onto a huge transparent canvas
    temp = Image.new('RGBA', (3000, 1500), (0,0,0,0))
    draw = ImageDraw.Draw(temp)
    draw.text((0,0), text, font=font, fill=fill)
    # getbbox() tightly wraps the visible pixels, removing all font padding
    bbox = temp.getbbox()
    return temp.crop(bbox)

# 1. Render and crop texts tightly
img_tue = get_cropped_text("TUE", (255, 255, 255))
img_v21 = get_cropped_text("V21", (176, 196, 238))

# 2. Resize them to precisely fit the margins
# Target width is exactly 1024 - (8 * 2) = 1008
target_w = size - (margin * 2)

# Vertically, TIA icons are extremely dense.
# Let's allocate 52% of the height to V21, and 42% to TUE
target_h_v21 = int(size * 0.52)
target_h_tue = int(size * 0.42)

# High-quality Lanczos resize stretches the text gracefully and preserves antialiasing perfectly
img_tue = img_tue.resize((target_w, target_h_tue), Image.Resampling.LANCZOS)
img_v21 = img_v21.resize((target_w, target_h_v21), Image.Resampling.LANCZOS)

# 3. Position them EXACTLY
x = margin

# V21 must touch the bottom margin (size - margin - height)
y_v21 = size - margin - target_h_v21
img.paste(img_v21, (x, y_v21), img_v21)

# TUE sits right above V21. Let's make the gap extremely small (1px in final icon = 4px here)
gap = 1 * scale
y_tue = y_v21 - gap - target_h_tue
img.paste(img_tue, (x, y_tue), img_tue)

# 4. Final high-quality downscale to 256x256
img_final = img.resize((base_size, base_size), Image.Resampling.LANCZOS)

out_path = "E:/Project/PLC/TiaUnifiedFaceplateExporter/src/TiaUnifiedFaceplateExporter/app.ico"
img_final.save(out_path, format="ICO", sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print("Precision margin icon saved.")
