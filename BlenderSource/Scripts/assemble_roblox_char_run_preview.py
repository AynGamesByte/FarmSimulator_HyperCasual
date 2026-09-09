"""Assemble render outputs into an animated comparison and pose contact sheet."""
from pathlib import Path
from PIL import Image, ImageDraw

base = Path(r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Previews")
frames_dir = base / "ROBLOX_CHAR_RUN"
frames = []
for frame in range(1, 21):
    canvas = Image.new("RGB", (1040, 620), (30, 35, 43))
    draw = ImageDraw.Draw(canvas)
    for i, (view, label) in enumerate((("threequarter", "3/4"), ("side", "SIDE"))):
        with Image.open(frames_dir/f"{view}_{frame:02d}.png") as im:
            canvas.paste(im.convert("RGB"), (i*520, 40))
        draw.text((i*520+20, 14), f"{label}   |   RBX_Run   |   30 FPS", fill="white")
    frames.append(canvas)
frames[0].save(base/"ROBLOX_CHAR_RUN_preview.gif", save_all=True, append_images=frames[1:],
               duration=[30, 30, 40]*6+[30, 40], loop=0, disposal=2)
chosen = [1, 3, 6, 9, 11]
sheet = Image.new("RGB", (5*312, 2*388), (30, 35, 43))
draw = ImageDraw.Draw(sheet)
for row, view in enumerate(("threequarter", "side")):
    for col, frame in enumerate(chosen):
        with Image.open(frames_dir/f"{view}_{frame:02d}.png") as im:
            im = im.convert("RGB").resize((312, 348), Image.Resampling.LANCZOS)
            sheet.paste(im, (col*312, row*388+40))
        draw.text((col*312+12, row*388+14), f"{view} / frame {frame}", fill="white")
sheet.save(base/"ROBLOX_CHAR_RUN_poses.jpg", quality=92)
print(base/"ROBLOX_CHAR_RUN_preview.gif")
print(base/"ROBLOX_CHAR_RUN_poses.jpg")
