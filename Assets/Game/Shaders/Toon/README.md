# Toon shaders

Two pieces make the Wind Waker style look:

| File | What it is |
| --- | --- |
| `ToonLighting.hlsl` | Toon lighting (main light, shadows, point/spot lights, rim) for a Shader Graph Custom Function node |
| `Outline.shader` | Hand-written inverted-hull outline, added as a second material |

## Set up the toon graph

1. Create > Shader Graph > URP > **Unlit Shader Graph**, name it `ToonLit`.
2. In Graph Settings, turn **Cast Shadows** on.
3. Add a **Custom Function** node: Type `File`, Source `ToonLighting.hlsl`, Name `ToonLighting`.
4. Inputs, in this order: `PositionWS` (Vector3), `NormalWS` (Vector3), `ViewDirWS` (Vector3), `ScreenUV` (Vector2), `BaseColor` (Vector3), `ShadowColor` (Vector3), `RampThreshold` (Float), `RampSmoothness` (Float), `RimColor` (Vector3), `RimAmount` (Float). Output: `Color` (Vector3).
5. Connect: Position node (World), Normal Vector node (World), View Direction node (World), Screen Position node (Default). Expose the rest as properties. Plug `Color` into Base Color.
6. In Graph Settings, turn **Keep Lighting Variants** on. An Unlit graph normally strips URP's lighting keywords (main light shadows, additional lights, soft shadows, the Forward+ cluster loop...). This option keeps them, so the shadow and extra-light code in `ToonLighting.hlsl` is compiled in. It replaces adding those keywords to the Blackboard by hand.

Starting values: ShadowColor `(0.45, 0.45, 0.65)`, RampThreshold `0`, RampSmoothness `0.02`, RimColor white, RimAmount `0.25`.

## Materials

`Assets/Materials/Toon/M_Toon_Parent.mat` is the parent. `M_Toon_Hero`, `M_Toon_Gem` and `M_Toon_Ground` are **Material Variants** of it: they only override Base Color (the ground also turns Rim Amount off, because flat ground seen at a low angle would be all rim). Change Shadow Color or the ramp on the parent and every variant follows. `M_Outline.mat` uses `Louna/Outline`.

Test scene: `Assets/Scenes/ToonTest.unity`.

## Use the outline

On a MeshRenderer, add a second element to Materials and give it a material using `Louna/Outline`. Unity shows a warning about more materials than submeshes; that is expected for this technique.

Limit: meshes with hard edges (split normals, like a default cube) show gaps in the outline. Smooth-shaded meshes work best.
