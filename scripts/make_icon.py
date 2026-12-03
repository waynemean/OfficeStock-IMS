# -*- coding: utf-8 -*-
"""生成办公用品库存管理系统图标（蓝色档案盒 + 清单），输出多尺寸 ICO。"""
import os
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'src', 'InventoryManager', 'app.ico')

# 以 256 为基准绘制，再缩放生成多尺寸 ICO
S = 256
img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

# 背景圆角方形（深蓝渐变近似：分层矩形）
def rounded_rect(draw, box, radius, fill):
    draw.rounded_rectangle(box, radius=radius, fill=fill)

rounded_rect(d, (8, 8, 248, 248), 44, (30, 86, 160, 255))
rounded_rect(d, (16, 16, 240, 240), 38, (46, 116, 198, 255))
rounded_rect(d, (16, 16, 240, 128), 38, (58, 134, 218, 255))

# 档案盒主体（白色盒子）
d.rounded_rectangle((44, 78, 212, 196), radius=14, fill=(245, 249, 255, 255))
# 盒盖
d.rounded_rectangle((38, 66, 218, 100), radius=10, fill=(226, 238, 252, 255))
# 盒盖阴影线
d.line((44, 100, 212, 100), fill=(180, 205, 235, 255), width=3)
# 盒正面标签
d.rounded_rectangle((72, 118, 184, 172), radius=8, fill=(255, 255, 255, 255), outline=(150, 180, 215, 255), width=2)
# 标签上的清单线条
for i, y in enumerate((132, 146, 160)):
    d.rounded_rectangle((84, y, 150 if i < 2 else 128, y + 6), radius=3, fill=(90, 140, 200, 255))
# 清单对勾（绿色）
d.line((158, 150, 168, 160, 184, 138), fill=(40, 175, 110, 255), width=7, joint='curve')

# 顶部小文件卡片（象征办公用品/单据）
d.rounded_rectangle((150, 40, 208, 92), radius=8, fill=(255, 255, 255, 255), outline=(200, 220, 240, 255), width=2)
d.line((160, 56, 198, 56), fill=(120, 160, 210, 255), width=4)
d.line((160, 68, 190, 68), fill=(120, 160, 210, 255), width=4)
d.line((160, 80, 184, 80), fill=(120, 160, 210, 255), width=4)

sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
img.save(OUT, format='ICO', sizes=sizes)
print('ICON:', OUT)
print('SIZE:', os.path.getsize(OUT), 'bytes')
