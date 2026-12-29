# Graphics: twelve techniques, on and off

Taken from the running game by `tools/proof.sh`: same camera, same moment, one switch. The same switches are in the game under Settings, Graphics lab. *Difference* is the average change over the whole picture; *touched* is the share of pixels that change visibly (more than 3 percent).

| # | Technique | On | Off | Difference | Touched | Look at |
| --- | --- | --- | --- | --- | --- | --- |
| 01 | Procedural noise | ![on](graphics/01-noise-on.jpg) | ![off](graphics/01-noise-off.jpg) | 2.09 % | 21.8 % | Limewash, thatch and planks up close: no surface is one colour |
| 02 | Normal mapping | ![on](graphics/02-normal-on.jpg) | ![off](graphics/02-normal-off.jpg) | 1.15 % | 8.3 % | Stones and boards catch the low sun although the walls are flat |
| 03 | Roughness map | ![on](graphics/03-roughness-on.jpg) | ![off](graphics/03-roughness-off.jpg) | 0.58 % | 1.6 % | Worn metal shines where hands have been and is dull where they have not |
| 04 | Ambient occlusion | ![on](graphics/04-occlusion-on.jpg) | ![off](graphics/04-occlusion-off.jpg) | 2.88 % | 34.0 % | Under the eaves, between things, where walls meet the ground |
| 05 | Soft directional shadows | ![on](graphics/05-shadows-on.jpg) | ![off](graphics/05-shadows-off.jpg) | 0.88 % | 1.9 % | The long evening shadows of the farm get softer the further they fall |
| 06 | Subsurface scattering | ![on](graphics/06-subsurface-on.jpg) | ![off](graphics/06-subsurface-off.jpg) | 3.22 % | 17.6 % | The sun comes through the wings |
| 07 | Planar reflection | ![on](graphics/07-reflection-on.jpg) | ![off](graphics/07-reflection-off.jpg) | 3.45 % | 35.1 % | The lake holds the whole mountain upside down |
| 08 | Water caustics | ![on](graphics/08-caustics-on.jpg) | ![off](graphics/08-caustics-off.jpg) | 1.86 % | 16.4 % | Light moving on the bed of the river |
| 09 | Fresnel rim light | ![on](graphics/09-rim-on.jpg) | ![off](graphics/09-rim-off.jpg) | 1.02 % | 5.3 % | An edge of sky round the dragon that lifts it off the hill behind |
| 10 | Volumetric fog | ![on](graphics/10-fog-on.jpg) | ![off](graphics/10-fog-off.jpg) | 21.53 % | 86.6 % | Morning mist in the valley and shafts between the trees |
| 11 | Emissive bloom | ![on](graphics/11-bloom-on.jpg) | ![off](graphics/11-bloom-off.jpg) | 0.38 % | 0.1 % | Lit windows and lanterns glow in the dark; nothing else does |
| 12 | ACES filmic tone mapping | ![on](graphics/12-aces-on.jpg) | ![off](graphics/12-aces-off.jpg) | 4.42 % | 70.3 % | The sun can be in the picture without burning a hole in it |
