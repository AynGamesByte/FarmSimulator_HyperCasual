from pathlib import Path
import json
import re
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageStat

root = Path.cwd()
tmp = root / 'tmp'
font = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 22)
labels = [
    ('StylizedOceanWater_Lite', 'Твой пресет + деформация'),
    ('StylizedOceanWater_Calm', 'Calm — спокойная вода'),
    ('StylizedOceanWater_Tropical', 'Tropical — яркий океан'),
    ('StylizedOceanWater_Roblox', 'Roblox — чёткий узор'),
]
overview = Image.new('RGB', (1320, 848), '#232535')
draw = ImageDraw.Draw(overview)
for index, (name, label) in enumerate(labels):
    x = 20 + index % 2 * 650
    y = 14 + index // 2 * 416
    image = Image.open(tmp / f'ocean-presets-{name}.png').convert('RGB')
    image = image.resize((630, 354), Image.Resampling.LANCZOS)
    draw.text((x, y), label, font=font, fill='#e8f7ff')
    overview.paste(image, (x, y + 40))
overview.save(tmp / 'ocean-presets-comparison.png')

crop = (0, 340, 1280, 720)
disabled_a = Image.open(tmp / 'ocean-deformation-disabled-00.png').convert('RGB').crop(crop)
disabled_b = Image.open(tmp / 'ocean-deformation-disabled-12.png').convert('RGB').crop(crop)
enabled_a = Image.open(tmp / 'ocean-deformation-frame-00.png').convert('RGB').crop(crop)
enabled_b = Image.open(tmp / 'ocean-deformation-frame-12.png').convert('RGB').crop(crop)
disabled_delta = ImageStat.Stat(ImageChops.difference(disabled_a, disabled_b)).mean
enabled_delta = ImageStat.Stat(ImageChops.difference(enabled_a, enabled_b)).mean
frames = []
for i in range(13):
    water = Image.open(tmp / f'ocean-deformation-frame-{i:02}.png').convert('RGB').crop(crop)
    water = water.resize((960, 285), Image.Resampling.LANCZOS)
    frame = Image.new('RGB', (960, 330), '#232535')
    ImageDraw.Draw(frame).text((12, 9), 'Только деформация: прокрутка пены остановлена. Ускорено ×4.', font=font, fill='#e8f7ff')
    frame.paste(water, (0, 45))
    frames.append(frame)
frames[0].save(tmp / 'ocean-deformation-demo.gif', save_all=True, append_images=frames[1:], duration=250, loop=0, disposal=2)

material_path = root / 'Assets/FarmingIsland/Materials/Environments/StylizedOceanWater_Lite.mat'
original = (tmp / 'ocean-user-settings-before-deformation.mat').read_text()
current = material_path.read_text()
snapshot = (root / 'Assets/FarmingIsland/Materials/Environments/WaterPresets/StylizedOceanWater_UserOriginal.mat').read_text()
strip_new = lambda s: re.sub(r'^    - _FoamDistortion:.*\n', '', s, flags=re.M)
snapshot = snapshot.replace('m_Name: StylizedOceanWater_UserOriginal', 'm_Name: StylizedOceanWater_Lite')
shader = (root / 'Assets/FarmingIsland/Shaders/Stylized Ocean Water Lite.shader').read_text()
report = {
    'disabled_distortion_mean_rgb_delta': disabled_delta,
    'enabled_distortion_mean_rgb_delta_without_foam_scroll': enabled_delta,
    'current_user_settings_preserved': strip_new(current) == original,
    'user_original_snapshot_matches': strip_new(snapshot) == original,
    'texture_reads': shader.count('SAMPLE_TEXTURE2D('),
    'depth_reads': shader.count('SampleSceneDepth('),
    'passes': shader.count('        Pass\n'),
    'presets': [p.name for p in (root / 'Assets/FarmingIsland/Materials/Environments/WaterPresets').glob('*.mat')],
}
(tmp / 'ocean-deformation-validation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(report, ensure_ascii=False))
assert max(disabled_delta) <= 0.05, 'Pattern changes even with distortion disabled.'
assert max(enabled_delta) > 0.5, 'Deformation is not visibly changing the pattern.'
assert report['current_user_settings_preserved']
assert report['user_original_snapshot_matches']
assert report['texture_reads'] == 4 and report['depth_reads'] == 1 and report['passes'] == 1
