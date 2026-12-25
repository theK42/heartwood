# Heartwood Graphics

A small shader library for URP projects, to use in place of URP Lit. It still runs on URP and uses its basic
includes. It grew out of [Presentiment](https://github.com/theK42/Presentiment), which has the experiments and
measurements behind it, and more effects to copy from (blur, depth of field, transitions, other looks and outlines).

**Limits, on purpose.** One main light with shadows, ambient, linear fog, and a light of its own for each UI camera.
No additional lights, lightmaps, reflection probes, decals or SSAO. A game that needs more writes its own shader from
the pieces here, rather than this growing a keyword for it.

None of it has been measured on a phone yet.

## Shaders

| Shader | For |
| --- | --- |
| `Heartwood/Model` | 3D models, one plain color. No textures or shadows yet. |
| `Heartwood/Toon` | Flat light and shade, a highlight, normal and occlusion maps, casts and receives shadows. |
| `Heartwood/Outline Hull` | An outline, as a second material on the same renderer. Needs smooth normals. |
| `Heartwood/Model Masked Depth` | Drawn before a model in a mask with soft edges, or its far side shows through. |
| `Heartwood/UI Masked` | UI (images) in the same `ViewportMask` as models. |
| `Heartwood/UI Additive` | UI that adds light, such as canvas particles. Works with `RectMask2D`. |

One material serves the world and UI at once, as lighting belongs to the camera.

## Components (`Heartwood.Rendering`, assembly `Heartwood.Graphics`)

- `CameraLighting`: put it on a camera to give what it draws a light of its own, or set `SceneLight`. Cameras without
  one use the scene's light. `View.SetModel`'s cameras get one by themselves.
- `ViewportMask`: masks models and UI to a rect on a Screen Space - Camera canvas: hard, soft or by a texture. Give
  what is inside materials from its `Material(source)`.
- `CellClip`: keeps models inside their own table cells, at no cost in materials.
- `LeanCamera.Apply(camera)`: turns off what URP would otherwise do for every camera, even one that draws nothing.

## A shader of your own

Start from `Model.shader`, or `Toon.shader` for textures and shadows. Include, by their full paths
(`Packages/com.thek42.heartwood.graphics/Shaders/...`):

- `ModelFeatures.hlsl`: light, fog, normal maps, masks and cells. Its comments say what a shader must declare.
- `ModelShadows.hlsl`, to receive shadows. It has to be `#include_with_pragmas`, directly in the pass.
- `ModelShadowCaster.hlsl`, for the pass that casts them.

## Variant budgets

Say in a comment how many variants a shader may have, over all its passes:

```hlsl
// Variant budget: 2 (unmasked and masked).
```

```
unity command heartwood.shaders variants            # counts against budgets; --all lists shaders without one too
unity command heartwood.shaders variants --strict   # fails if any is over, for scripts
```

This counts every combination in the source, before stripping. To keep to a budget, make what varies by scene, camera
or screen a constant, or use `#pragma dynamic_branch`, as shadows do here: it is free. In a test:

```csharp
foreach (var report in ShaderBudget.InspectAll("Assets")) Assert.IsFalse(report.Over, report.ToString());
```

(`ShaderUtil.GetVariantCount` in Unity counts `dynamic_branch` too. The build log's "Full variant space" doesn't.)

## Tests

They run in a project that lists the package under `testables` in its `manifest.json`, as Presentiment does.
