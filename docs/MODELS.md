# Models: how they are made, and the full list

Every 3D thing in the game is written in Blood and built by Bloodshot. Read this page, then `models/_kit/kit.blood` and `models/_kit/more.blood` (helpers), `docs/mats.txt` (the only material names allowed) and, for technique, the finished models of an earlier game: `~/idle8/ref-bttb/while-youre-up-there/models/{props,nature,people,house}.blood` (same helpers, same owner, free to borrow from). Bloodshot's own guide is `~/idle8/bloodshot/skills/bloodshot/references/geometry.md`.

## Workflow

```
models/<family>/main.blood      registry: make(name) -> Option<Model>, ALL, main()   (copy models/test/main.blood)
models/<family>/*.blood         namespace bloodshot.FAMILY     (the word FAMILY is replaced when building)
models/build.sh <family> [names]          builds, bakes corner darkness (AO), packs into the game, photographs
tools/peek.sh <names>                     photographs only: build/peek/<name>.png.  VIEWS="0,10 90,10"  ZOOM=2.5 AT=x,back,up  RES=900  SHEET=out.png
```

- Metres, +Y up, **+Z is the front**, +X is the model's own left. Origin on the ground, in the middle, unless the list says otherwise. Bottom at y = 0.
- `m.add(node, mat, mesh)` or `m.dyed(node, mat, mesh, |p, n| ink(0xRRGGBB, amount))`. Node is `"body"` unless the list names moving parts. Moving parts are modelled in place; their pivot is written in the list.
- Dye is how you paint: grime in corners, sun-bleached tops, worn edges, soot, moss at the foot, hand-rubbed handles, colour differences between neighbouring boards and stones. **No part may be one flat colour.**
- Tiling detail (wood grain, weave, stone, scales) comes from the material at run time, at real-world scale. You model what changes the outline or catches light: bevels, laps, gaps, nails, hoops, folds, chips, sag, crooked lines.
- `name_l1` (about 30 % of the triangles) and `name_l2` (about 8 %) are made automatically. Look at their triangle counts. Thin leaves and many small boxes do not simplify well: for those give your own `name_l1` / `name_l2` from `make()` (fewer, bigger pieces).

## The look

Golden-hour storybook realism. Think of the best Ghibli backgrounds built as real objects: slightly chunky, slightly crooked, generous shapes, everything handmade and used. Roofs sag. Chimneys lean. Silhouette reads at thumbnail size. Exaggerate the one feature that says what it is. Real materials, never toy plastic. Dye palette: honey, terracotta, barn red, cream, moss, slate blue; saturated accents small.

The player flies past these at every scale, first with a spoon-sized eye and later as a giant, so buildings need real detail at window and door height and a strong roofline.

**Triangles (full model):** hand-size things 800 to 3,500; farm things 2,000 to 6,000; people and animals 3,000 to 6,000; houses 6,000 to 16,000; landmarks up to 25,000; plants 300 to 3,000. The dragon up to 30,000. Do not waste them on hidden faces.

**Bar:** a hero asset you could put on a poster. Build it, **open the picture and look at it**, fix the worst thing, repeat: at least two look-and-fix passes per model, three on heroes (marked *). Check for inside-out faces (`inside-out` in the bake line should be near 0 except for leaves), floating pieces, wrong scale, holes.

## List

H is the longest dimension in metres. Stealable things are a bit larger than life on purpose.

### small1
spoon .20* (the first and last thing in the game: an old silver spoon, worn, engraved with a tiny barn on the handle) · teacup .13 · teapot .28 · pan .50 (copper, iron handle, blackened base) · candle .22 (brass holder, drips; flame node `flame`) · key .16 · watch .13 (pocket watch, open lid, chain) · spectacles .17 · lantern .42 (glass, `flame` node) · eggcup .11 (with an egg in it) · thimble .07 · coin .05 · coins .35 (a loose heap of about 40 coins) · goblet .24 · crown .24

### small2
apple .12 · pie .34* (lattice crust, one slice out) · cheese .32 · yarn .18 (ball with two needles) · sock .32 (striped, hung by a peg) · teddy .36* · boot .38 · book .28 · jam .17 (cloth lid, string) · bread .36 · cushion .42 · hat .42 (straw, ribbon) · cake .34 · doll .34 · crate 1.0 · sack .8 · basket .5

### farm
pumpkin .65 · churn .95 (milk churn) · hen .48* · barrow 1.6 (wheelbarrow) · scarecrow 2.1* · skep .8 (straw beehive on a stand) · barrel .95 · hay 1.3 (bale) · sheep 1.35* · laundry 3.0 (two posts, line, shirts, one enormous pair of bloomers) · weathervane 1.3 (a cockerel) · cow 2.5* · pig 1.35 · cart 3.4 · trough 1.8 · plough 2.0

### market
stall 3.2* (striped awning, produce) · rowboat 3.7 · statue 4.2* (a pompous mayor on a plinth, pigeon on the hat) · bell 1.7 (bronze church bell with yoke) · signboot 1.9 (a giant painted boot, a cobbler's sign, on its bracket) · carriage 4.4* · well 3.0 · haystack 4.6 · bandstand 7.5 · maypole 8.0 · fountain 4.8 · lamppost 3.2 (`glow` for the light) · bench 1.7 · signpost 2.6 · bunting 8.0 (a sagging string of flags between two poles)

### houses
farmhouse 15* (the hero of act one: thatch or old tile roof, warm windows with deep open sills on the south (+Z) side at 1.1 m and 3.6 m, a porch, chimney, climbing rose, water butt; `glow` behind the glass) · cottage 9* · townhouse_a 12 (half-timbered) · townhouse_b 11 (plaster, slate) · townhouse_c 14 (tall, stepped gable) · inn 15 (gallery, hanging sign) · mill 15 (watermill; node `wheel`, axle along X, its centre written in a comment) · bridge 28 (stone, three arches, runs along X, deck at y = 5, feet to y = -4) · shed 4.5 (stone, slate) · outhouse 2.4

### big
barn 17* (the title of the game: barn red, white trim, hayloft door open, gambrel roof, crooked weathervane post, lantern over the door; doors ajar) · church 28* (steeple, bell opening, clock) · windmill 19* (node `sails`, axle along Z, centre in a comment) · dovecote 8 · townhall 20 (arcade, clock tower) · barge 15 · catapult 7 · watchtower 18 (timber) · granary 9 (on staddle stones) · forge 9 (open front, `ember` hearth)

### castle
keep 46* · gatehouse 24* · wall 20 (straight run along X, walkway, crenellations, joins end to end) · tower 32 (round, tiled cone roof) · banner 6 (node `cloth`) · tent 6 · trebuchet 14 · brazier 3.2 (iron basket on a stone foot; unlit; coals node `coals` in `black`) · abbey 52* (half ruined) · viaduct 84 (three tall arches along X, feet to y = -8)

### nature
oak 9* · birch 11 · pine 16 · willow 10 · appletree 5.5 (with apples) · bush 1.4 · hedge 3.0 (straight run along X) · tuft .5 (grass clump, under 60 tris) · tallgrass .9 · flowers_a .45 (poppies) · flowers_b .35 (daisies and cornflowers) · reeds 1.9 · lily .7 (pads and one flower, lies on y = 0) · fern .7 · mushroom .16 · wheat 1.0 · rock_a 1.2 · rock_b 1.6 · rock_c .7 · boulder 5 · log 2.4 · stump 1.0. Trees are drawn by the thousand: full ≤ 3,000 tris, own `_l1` ≤ 500, own `_l2` ≤ 90, same silhouette and colour.

### wild
crag 60 (rock tower) · cloud 90* (a fat storybook cloud you can carry; `white`) · grove 62* (a round piece of forest pulled up with its soil and roots) · fieldroll 72* (a whole ploughed field rolled up like a carpet, hedge at the edge, one confused sheep) · hill 95 (a hill with one tree and a gate) · snowcap 120 (the top of a mountain) · lakemoon 42 (the moon's reflection, lifted off the lake: a wobbling silver disc, thin, `glow`) · stonering 26 · cave 10* (the dragon's den: an open-fronted rock alcove 10 m wide, 7 m high, 9 m deep, front open to +Z, flat sandy floor at y = 0 with a shallow bowl in the middle, rock shelves along both side walls and the back at heights 1.2, 2.4 and 3.6, roots hanging from the roof; keep the front and top-front clear so a camera at (0, 3.5, 11) sees everything) · chest .9 (open, coins) · gem .1

### folk
Each person has nodes `body` (with legs), `head` (pivot at the neck), `arm_l`, `arm_r` (pivots at the shoulders, arms hanging down, hands ready to hold something); pivots in comments **and** in `docs/pivots.txt`. granny 1.6* (kind, stout, apron, bun) · farmer 1.8* · villager_a 1.75 · villager_b 1.65 · child 1.1 · knight 1.9* · king 1.8 (short, large crown, dressing gown) · broom 1.5 · pitchfork 1.6. Animals: cat .55* (nodes `body`, `head`, `tail`; a ginger farm cat with opinions) · dog .85 · goose .8 (`body`, `head`) · jackdaw .36 (`body`, `wing_l`, `wing_r`; wings spread) · swallow .18 (same nodes, very few triangles)

### dragon
See `docs/CONTRACT.md`, "The dragon". dragon 1.0* and what it wears.

### mother
The mountain is asleep, and she is your mother. mother_head 130* (a huge old dragon's head, chin on the ground, shape kin to `dragon` but ancient: rock, moss, ledges, small pines growing on the brow; nodes `body`, `lid_l`, `lid_r` closed eyelids, `eye_l`, `eye_r` behind them in `eye`/`pupil` dyed gold, `jaw`) · mother_claw 70 (a forefoot like a cliff) · mother_spine 45 (one mossy back plate, a crag that is too regular) · mother_wing 260 (a folded wing lying as a long cliff, ribs like buttresses) · fence 3.0 (post and rail along X, joins end to end) · fieldwall 3.0 (dry stone, joins) · gate 3.0 · jetty 9 (planks along Z over water, deck y = .8, legs to y = -3) · milestone .9 · woodpile 1.8 · grave .9 · birdbath 1.1
