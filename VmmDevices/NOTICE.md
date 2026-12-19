# NOTICE

VmmDevices reproduces behaviour of **VMagicMirror** (https://github.com/malaybaku/VMagicMirror).
Logic ported or adapted from it includes: the hand IK state switching, the typing motion, the keyboard
layout and finger map, the random-key list, and the timing constants.

VMagicMirror is distributed under the MIT License:

```
MIT License

Copyright (c) 獏星(ばくすたー)@baku_dreameater

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Gamepad model

`Gamepad/VmmGamepadModelData.cs` contains mesh data converted from VMagicMirror's gamepad model
(`Assets/Dependencies/Negyek/GameControllerModel/GamePad.fbx`).

- Gamepad model by **Negyek**, licensed under **Creative Commons Attribution 4.0 International (CC BY 4.0)**
  (https://creativecommons.org/licenses/by/4.0/).
  Source: VMagicMirror, introduced in https://github.com/malaybaku/VMagicMirror/pull/616
  (credited in VMagicMirror's `docs/credit_license.md`).
- Changes made: the single mesh was split into per-part meshes (body, sticks, buttons…), rescaled to 15.5 cm width,
  converted to Unity axes, and quantised. The original texture is not included; colours are set per part at runtime.
  The conversion script is `tools/export_vmm_gamepad.py`.

No other VMagicMirror assets (models, textures) are bundled.
