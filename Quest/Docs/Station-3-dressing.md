# Station 3 procedural dressing

The scene uses the team's gas station as the architectural base. The Blender forecourt kit provides the redesigned dispensers, curved hoses, recessed controls, canopy trim and storefront framing. Station 3 is an original location. The scene uses visible production principles from Rockstar's location references and GDC environmental storytelling alongside real dispenser references. [Rockstar launch gallery](https://www.rockstargames.com/VI/launch-gallery) · [What Happened Here?](https://www.worch.com/2010/03/11/gdc-2010/)

## Edit the operator profile

Edit `Assets/EMS/Resources/StationDressingProfile.json`, then restart Play to rebuild. Keep the integer `Seed` fixed when comparing profile changes. The parser validates the selected enums, required tuning scalars, ID uniqueness, and bounds. It creates a typed `OccupantProfile` before generating the layout or instantiating the site.

| Input | Controls |
| --- | --- |
| `wealth_tier` | Eligible equipment and material choices across the catalog |
| `maintenance_habit` | Amount of visible rub, threshold wear and patchwork |
| `tidiness` | Probability that a free work surface holds a personal or operational trace |
| `repair_style` | Appropriate repair materials or replacement choices |
| `emotional_tone` | Accent and silhouette options at authored mounts |
| `occupant_archetype` | Traces that make sense for the operator in this location |
| `Seed` | Repeatable variants and small angular offsets for the same document |

Stock, paperwork, notices and repairs should suggest the same working shift. A budget constraint can affect what equipment was bought. Maintenance and tidiness are independent author choices.

## How a layout is assembled

1. **Architecture and circulation.** Treat the modeled rooms and the established Quest walk map as fixed. Reject placements outside building bounds or penetrating a doorway, main aisle, delivery sightline, or patient working volume.
2. **Spatial cinematography.** Sort authored mounts by their priority in entry views. Resolve overlapping options consistently and constrain each mount's alignment to its designed view. A hand-placed camera position remains useful for deciding which objects warrant priority.
3. **Functional anchors.** Reserve fitted shelves, boards and equipment before any clutter.
4. **Behavioral traces.** Choose small operational props by profile weight and seed. Each mount has its own deterministic random sequence. Keep variations inside the mount's clearance.
5. **Surface history.** Add eligible wear and repair overlays. Wind-tagged notices can flex gently on the incident clock. The pause state freezes the motion.

The view batches mounted items into a small number of meshes and uses one atlas. Assets move with the station when a route checkpoint repositions it. None of the added dressing meshes participates in room collision.

## Review light and framing

`Station3Lighting.json` describes the interior contour and exposure response used by the shared station surface. Exterior light is warmer than shaded ambient fill. An authored indoor bounce term softens shadows and the brightness adapts smoothly at the threshold. The station materials roll highlights with a fitted ACES luminance curve. These are scoped material operations and an authored light model. Compare the exterior, threshold, main aisle, and service wall at the same eye height. [ACES fit by Krzysztof Narkowicz](https://knarkowicz.wordpress.com/2016/01/06/aces-filmic-tone-mapping-curve/)

Inspect the forecourt pump LOD switches and tiny details from actual route distances. Verify visually that the entrance label, fire, working area, and tools still read before adding secondary details. Use the Station 3 QA runner for the planner, rendering, and interaction checks and the Quest metrics tool for device timing.
