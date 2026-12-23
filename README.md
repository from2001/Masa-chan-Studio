<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Brand/mark-and-name-white.svg">
    <img src="Brand/mark-and-name-black.svg" alt="The mark of Masa-chan Studio: a circle, with the way it came to be visible inside it" width="420">
  </picture>
</p>

<p align="center"><code>z = exp(i*t); p = z + s*z^2/phi</code></p>

This is the logo of Masa-chan Studio and its opening: 15 seconds with sound, drawn by the one line of code above.
It is a Unity package, so that every work of the studio can begin with it.

## The opening

[![The opening: a circle opens, closes again, and becomes the sign of STYLY](Media/opening.webp)](Media/opening.mp4)

This preview is silent. The film with sound: [opening.mp4](Media/opening.mp4) (full HD, 15 seconds).

## Logo Philosophy — A World Without Borders

The logo of Masa-chan Studio is based on a circle drawn by a single line.

A circle drawn on a flat surface divides the world into inside and outside. But when the circle floats in space, that border takes on
a different meaning. Change your point of view, and you notice that inside and outside are one continuous space.

The relationship between the real and the virtual is much the same. As it changes shape, the circle moves into its own inside. Its
path never breaks, and it connects inside and outside.

The path of the changing circle builds up in space and expresses time as depth. The path already drawn stands for the past, the line
being drawn now for the present, and the space where nothing has been drawn yet for the future.

When the circle closes again, a small knot remains. It is a sign that what looked like two was connected as one.

The two circles that create this form are in the golden ratio. A form born from a number that cannot be divided evenly symbolises that
the world, too, cannot simply be divided into two.

Inside and outside, real and virtual, past and future.

Change your point of view, and they appear as one continuous world.

To explore a world without borders.

That is the thought behind the creative work of Masa-chan Studio, and this logo carries it.

### Logo Philosophy — 境界のない世界

Masa-chan Studioのロゴは、一本の線が描く円をモチーフとしている。

平面に描かれた円は、世界を内と外に分ける。しかし、円が空間に浮かぶと、その境界は意味を変える。視点を変えることで、内と外はひと続きの空間であることに気づく。

現実とヴァーチャルの関係も、これに似ている。円は形を変えながら、自らの内側へと入り込んでいく。その軌跡は途切れることなく、内と外をつないでいる。

変化していく円の軌跡は空間に積み重なり、時間を奥行きとして表現する。描かれてきた軌跡は過去、いま描かれている線は現在、まだ描かれていない空間は未来を象徴している。

再び閉じた円には、小さな結び目が残る。それは、ふたつに見えていたものが、ひとつにつながっていたことのしるしである。

この造形を生み出すふたつの円の比率には、黄金比が用いられている。割り切れない数から生まれる形は、世界もまた単純にふたつには割り切れないことを象徴している。

内と外、現実とヴァーチャル、過去と未来。

視点を変えることで、それらはひとつの連続した世界として見えてくる。

境界のない世界を探求すること。

このロゴには、Masa-chan Studioの創作に対するそんな思想が込められている。

### How the line is drawn / 線の描き方

Nobody drew this circle. One line of code is still drawing it.\
この円は、誰かが描いたものではありません。一行の式が、いまも描きつづけています。

| | English | 日本語 |
|---|---|---|
| `z` | goes around the first circle | 1つ目の円をまわる点 |
| `z^2/phi` | goes around a second circle that rides on the first, twice as fast. The sizes are `1 : 1/phi`, the golden ratio | 1つ目の円に乗った2つ目の円を、2倍の速さでまわる点。大きさの比は `1 : 1/phi`、黄金比 |
| `s` | goes from 0 to 1 and back to 0: in eight steps, five to open and three to close | 0から1になり、また0に戻る値。8歩のうち5歩で開き、3歩で閉じる |

At the end the circle becomes the round sign of STYLY, the platform the works stand on.\
最後に、円はSTYLYの丸いマークになります。作品を支えるプラットフォームです。

## How to use it

**You need** Unity 6000.0 or newer, the Universal Render Pipeline and linear colour space. The vertex shaders read buffers, so it does
not work with WebGL 2. The headset it was made on is the PICO 4 Ultra Enterprise, with OpenGL ES 3.2.

### Add the package

*Window > Package Manager > + > Install package from git URL*, or in `Packages/manifest.json`:

```json
"com.masachan-studio.opening": "https://github.com/from2001/Masa-chan-Studio.git?path=/Unity#v1.0.0"
```

The number at the end keeps your project on that version until you change it.

### Let it play

Drag `Packages/Masa-chan Studio Opening/Runtime/StudioOpening.prefab` into the scene. It plays when the scene starts, 2.4 m in
front of the main camera, and calls `Finished` at the end.

To choose the moment yourself, for example when the headset is tracked, switch off *Play On Start*:

```csharp
using MasaChanStudio;

opening.Finished.AddListener(() => BeginTheWork());
opening.Play();
```

### Play it with your own clock

The picture depends on nothing but the time you give it. With a clock that several headsets share, all of them see the same.
Switch off *Play On Start*, start `opening.Sound` together with your clock, place the opening once and draw it every frame:

```csharp
opening.PlaceInFrontOf(eyePosition, gazeDirection);  // once
opening.Evaluate(secondsSinceItBegan);               // every frame, from 0 to StudioOpening.Length
```

### Darken the room

The opening is made of light and looks best when its surroundings are dark. `opening.Darkness` goes from 0 to 1 and back: use it
to dim your scene or the passthrough picture.

### Still pictures

| File in `Brand/` | For |
|---|---|
| `mark-and-name-black`, `mark-and-name-white` | the usual form, on light and on dark ground |
| `mark-black`, `mark-white` | where the name stands beside it anyway |

Each exists as `.svg` and as `.png` with a transparent background. `python Brand/make.py` draws them again from the formula.

## Rights

© 2026 Masa-chan Studio. All rights reserved. The code is open to read, and works of the studio and its partners load it from here.
Please do not use the name, the mark or the sound for anything else. The STYLY logo belongs to STYLY, Inc.: see its
[brand assets](https://styly.inc/brand-asset/).
