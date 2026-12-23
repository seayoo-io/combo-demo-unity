# Combo Adventure 美术来源

以本次选定的 B 版像素风概念图为参考，使用 ImageGen 为 Unity 制作四张空背景。每次输入使用相同的总提示和一段场景描述。图中不包含可交互元素。运行时以点采样显示，画面和命中区域在 480 × 270 逻辑坐标中共用同一缩放。

角色、敌人、拾取物、弹道、动画和特效见 [CombatArt](../../Assets/Scripts/Adventure/CombatArt/)，控制图标和面板绘制见 [PixelHud](../../Assets/Scripts/Adventure/PixelHud.cs)。字体沿用原工程 RoundFonts。音效及大厅旋律由 BattleSounds 和 HarborTheme 生成。

## 总提示

Game background extraction and redraw for our existing original game, use provided mockup as art reference. A single landscape 16:9 widescreen FULL BLEED illustration, exactly one scene, no split panels. Pure masterfully crafted 16-bit pixel art in the same grid size as reference, clean crisp visible square pixel clusters, pixel shading, sharply stepped lines, limited colors, nearest-neighbor quality. This is strictly an empty BACKGROUND LAYER for use in Unity. Remove ALL overlay objects including menus, buttons, numbers, bars, UI and characters. clean plate.

## Hangar.png

The TOP panel only. Sunny ocean robot hangar lobby background. Match this setting, palette and composition, redraw the TOP panel at full width in gorgeous hand-pixeled arcade style, steel hangar and overhead mechanical crane and dangling hook on the left, sparkling ocean and sunny seaside cliffs with white wind turbines on the right, large puffy ivory and pink clouds. Centered on floor MUST be the empty short raised horizontal elliptical sci-fi circular launch platform with glowing yellow perimeter, center x=50% y=65% of canvas, width 62% height 21%. Empty space above platform for character. Workshop tools and crates on outer edges. No character, no shadows of character, absolutely no UI or text.

## Arena1.png

Recreate the BOTTOM panel only as an EMPTY GROUND MAP. Dawn base: same muted medium blue steel plate floor as reference with occasional small vents or bolts, hazard yellow paint at very edges of arena, sci fi ocean base steel and yellow guard rails, supply crates and red pipes on outermost edges. High near-vertical orthographic camera looking down on uninterrupted floor extending to all edges. NO sky or horizon. Flat empty floor must fill inner 94% of image, subdued consistent value and neutral tones for excellent contrast for sprites later, no markings in center. Thin outer border of detailed props no wider than 4 percent of frame, mainly corners. No central platform, no shadows of characters, no diamond or gold pickups. No colored bullets, no enemies or characters or warning stripes inside the arena. Absolutely no UI, joystick, icons, letters, timer, health bar or words.

## Arena2.png

Recreate the BOTTOM panel only as an EMPTY GROUND MAP. Sandstorm mines: dusty warm copper/earth-toned metal plates and stone tiles buried in streaks of sand, on the very edges industrial mining pipes, cables, cacti, orange canyon rocks and a few glowing turquoise crystal clusters. Playable ground medium dark and muted. High near-vertical orthographic camera looking down on uninterrupted floor extending to all edges. NO sky or horizon. Flat empty floor must fill inner 94% of image, subdued consistent value and neutral tones for excellent contrast for sprites later, no markings in center. Thin outer border of detailed props no wider than 4 percent of frame, mainly corners. No central platform, no shadows of characters, no diamond or gold pickups. No colored bullets, no enemies or characters or warning stripes inside the arena. Absolutely no UI, joystick, icons, letters, timer, health bar or words.

## Arena3.png

Recreate the BOTTOM panel only as an EMPTY GROUND MAP. Orbital core: midnight violet tinted technological plate floor in dark lavender steel with a few faint hex etched lines. Neon cyan and violet energy conduits, luminous batteries, futuristic railings only on very edges. High near-vertical orthographic camera looking down on uninterrupted floor extending to all edges. NO sky or horizon. Flat empty floor must fill inner 94% of image, subdued consistent value and neutral tones for excellent contrast for sprites later, no markings in center. Thin outer border of detailed props no wider than 4 percent of frame, mainly corners. No central platform, no shadows of characters, no diamond or gold pickups. No colored bullets, no enemies or characters or warning stripes inside the arena. Absolutely no UI, joystick, icons, letters, timer, health bar or words.
