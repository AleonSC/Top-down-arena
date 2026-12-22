// MOCKUP: four new looks for the Rioter, drawn with the game's own primitives (WardenLook.cs, WorldRenderer.cs).
//   RIOTLOOK=0 (today) | 1 Jailbreak | 2 Scrap Armour | 3 Chain Gang | 4 Neon Convict. CAMAT=1010,560 ZOOM=5 NINJA=0, mode hud.
//   A row facing down: running, punching, bottle in hand, bottle wound up, Ball and Chain. RIOTT=<s>: that far into the run
//   (it loops every 1.396 s). RIOTPACK=1: a mob closing on you instead (ZOOM=1.5).
using System;
using System.Reflection;
using UnityEngine;
using Arena;

static partial class Shot
{
  static void RioterLookScene(Session host, Player me)
  {
    string look = Environment.GetEnvironmentVariable("RIOTLOOK");
    if (look == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    ArenaApp.RioterMockLook = int.Parse(look);
    var gm = host.Game; gm.Bot = false; gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Props.Clear(); gm.Wave = 4;
    foreach (var pl in gm.Players.Values) { pl.Offer = null; if (pl != me) pl.Pos = pl.Disp = new V2(300f, 200f); }
    bool pack = Environment.GetEnvironmentVariable("RIOTPACK") != null;
    me.Pos = me.Disp = pack ? new V2(1010f, 560f) : new V2(1010f, 860f); me.InvulnT = 1f; me.Aim = -MathX.Pi / 2f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    Func<V2, float, bool, bool, bool, Enemy> put = (at, face, bottle, cocked, ball) => {
      Enemy en = null;
      for (int n = 0; n < 400; n++) {
        en = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Rioter, at, 0f, 0, false });
        en.Phase = 0;
        if (Game.BottleRioter(en) == bottle) break;
        gm.Enemies.Remove(en.Id);
      }
      en.Phase = (byte)(cocked ? 1 : bottle ? 0 : 2);
      en.Variant = ball ? EnemyVariant.BallAndChain : EnemyVariant.None;
      en.SpawnT = 0f; en.Spawning = false; en.Pos = en.Disp = at; en.Facing = face; en.Traits = 0; en.Elite = false;
      return en;
    };
    float down = MathX.Pi / 2f;
    if (!pack)
      for (int i = 0; i < 4; i++) put(new V2(1010f + (i - 1.5f) * 58f, 515f), down, i == 1 || i == 2, i == 2, i == 3);
    else {
      var rng = new System.Random(4);
      for (int i = 0; i < 16; i++) {
        float a = i * 2.39996f, d = 70f + 100f * (float)Math.Sqrt((i + 0.5f) / 16f);
        var at = me.Pos + new V2((float)Math.Cos(a) * d * 1.7f, (float)Math.Sin(a) * d * 0.85f);
        put(at, (me.Pos - at).Angle + (float)(rng.NextDouble() - 0.5) * 0.4f, i % 5 == 1, false, i % 4 == 3);
      }
    }
    string rt = Environment.GetEnvironmentVariable("RIOTT");
    gm.AnimT = 20f + (rt == null ? 0.15f : float.Parse(rt, ci));
  }
}

namespace Arena
{
  public partial class ArenaApp
  {
    public static int RioterMockLook;

    partial void RioterMockDraw(Enemy e, V2 pos, float r, Rgba col, float t, ref bool done)
    {
      if (RioterMockLook <= 0) return;
      done = true;
      new RiotFig { A = this, Pos = pos, R = r, Col = col, T = t, Id = e.Id, Facing = e.Facing, Bottle = Game.BottleRioter(e), Cock = e.Phase == 1,
        Ball = e.Variant == EnemyVariant.BallAndChain, Look = RioterMockLook }.Draw();
    }

    struct RiotFig
    {
      public ArenaApp A; public V2 Pos; public float R, T, Facing; public Rgba Col; public int Id, Look; public bool Bottle, Cock, Ball;
      V2 f, s, tf, ts; float p, q;
      static readonly Rgba Ink = RioterInk, Skin = RioterSkin, Steel = new Rgba(0.66f, 0.71f, 0.78f), SteelLt = new Rgba(0.9f, 0.94f, 1f),
        Tee = new Rgba(0.95f, 0.94f, 0.9f), Red = new Rgba(0.86f, 0.16f, 0.17f), Rubber = new Rgba(0.2f, 0.2f, 0.23f), Slab = new Rgba(0.09f, 0.065f, 0.06f);
      bool Neon => Look == 4;

      V2 P(float a, float b) => Pos + f * (R * a) + s * (R * b);     // the floor frame: ahead, to its right
      V2 B(float a, float b) => Pos + tf * (R * a) + ts * (R * b);   // the torso's, turned with the punch

      public void Draw()
      {
        float ph = T * 9f + Id * 1.7f;
        p = Mathf.Sin(ph); q = Mathf.Cos(ph);
        V2.Axes(Facing, out f, out s);
        float twist = Cock ? -0.5f : (Ball ? 0.1f : 0.24f) * p;  // the shoulders turn into each punch
        V2.Axes(Facing + twist, out tf, out ts);
        Feet();
        if (Ball) { IronBall(); Hunched(); return; }
        Arm(-1); Arm(1);
        Torso(0.56f, 1.02f, -0.1f);
        Head(0.14f, 0.43f);
        if (Bottle) BottleOver();
      }

      Rgba Dark => Col.Mix(Ink, 0.42f).WithAlpha(1f);
      Rgba Lit => Col.Mix(new Rgba(1f, 0.93f, 0.75f), 0.4f);
      float Rot => tf.Angle;

      void Feet()  // legs striding under the body
      {
        for (int k = -1; k <= 1; k += 2)
        {
          float st = (Ball ? 0.35f : 0.8f) * p * -k;
          V2 hip = P(-0.15f, k * 0.36f), toe = P(-0.12f + st, k * 0.42f);
          A.Cap(hip, toe, R * 0.42f + 2.4f, Neon ? Col.WithAlpha(0.8f) : Ink);
          A.Cap(hip, toe, R * 0.42f, Neon ? Slab : Dark);
          A.Oval(toe + f * R * 0.12f, R * 0.27f, R * 0.17f, Facing, Neon ? Col : new Rgba(0.16f, 0.14f, 0.17f));
        }
      }

      V2 Hand(int k, out float punch)
      {
        punch = Mathf.Max(0f, p * k);
        if (Bottle && k == 1) return Cock ? P(-0.75f, 1.3f) : P(0.95f, 0.85f);
        if (Cock) return P(1.25f, -0.55f);  // aiming down the throw
        return P(1.02f + 0.72f * punch, k * (0.8f - 0.42f * punch));
      }

      void Arm(int k)
      {
        float punch; V2 hand = Hand(k, out punch), sh = B(-0.03f, k * 0.82f);
        V2 mid = sh + (hand - sh) * 0.5f + s * (k * R * 0.14f * (1f - punch)), dir = (hand - sh).Normalized();
        float w = 5.4f;
        if (Look == 3) Flail(k, hand, dir, punch);
        if (Look == 2 && k == 1 && !Bottle) Pipe(hand, punch);
        Rgba edge = Neon ? Col : Ink; float ew = Neon ? 2.2f : 2.8f;
        A.Cap(sh, mid, w + ew, edge); A.Cap(mid, hand, w * 0.86f + ew, edge);
        A.Cap(sh, mid, w, Neon ? Slab : Col); A.Cap(mid, hand, w * 0.86f, Neon ? Slab : Skin);
        if (!Neon)
        {
          A.Cap(sh + s * (-k * 0.9f), mid + s * (-k * 0.9f), 1.5f, Lit.WithAlpha(0.6f));
          V2 n = dir.Orthogonal();
          A.Line(mid - n * (w * 0.55f), mid + n * (w * 0.55f), 2.4f, Dark);  // the rolled sleeve
        }
        if (Look == 2 && k == -1) Tray(sh, hand, dir);
        // the fist: knuckles forward, a thumb, the broken cuff
        float fr = R * (0.27f + 0.05f * punch);
        A.Circle(hand, fr + (Neon ? 1.3f : RioterInkW), edge, 24);
        A.Circle(hand, fr, Neon ? Slab.Mix(Col, 0.35f) : Look == 3 ? Tee : Skin, 24);
        if (Neon) A.Circle(hand, fr * 0.45f, new Rgba(1f, 0.9f, 0.7f), 12);
        else
        {
          V2 side = dir.Orthogonal();
          for (int j = -1; j <= 1; j++)
            A.Line(hand + dir * (fr * 0.45f) + side * (j * fr * 0.42f), hand + dir * (fr * 0.95f) + side * (j * fr * 0.42f), 0.8f, Ink.WithAlpha(0.7f));
        }
        V2 wrist = hand - dir * (fr + 1.4f), wn = dir.Orthogonal() * (w * 0.62f);
        A.Line(wrist - wn, wrist + wn, 3.6f, Neon ? Slab : Ink);
        A.Line(wrist - wn, wrist + wn, 2.2f, Steel);
        A.Line(wrist - wn * 0.1f, wrist + wn * 0.6f, 1.1f, SteelLt);
        if (Look == 1) Links(wrist + s * (k * w * 0.6f), P(0.25f - 0.35f * p * k, k * 1.35f), 3);  // the snapped cuff chain, trailing
        if (punch > 0.75f)  // the haymaker lands: a short white streak
          A.Arc(hand, fr + 3.4f, 1.5f, Rgba.White.WithAlpha((punch - 0.75f) * 3f), 16, Facing - 0.8f, 1.6f);
      }

      void Links(V2 a, V2 b, int n)
      {
        for (int j = 1; j <= n; j++) Link(V2.Lerp(a, b, (j - 1) / (float)n), V2.Lerp(a, b, j / (float)n), j);
      }

      void Link(V2 a, V2 b, int j)  // one link: flat on (an open oval) and edge on (a bar) in turn
      {
        V2 d = (b - a).Normalized() * 0.7f, c = (a + b) * 0.5f; float ang = (b - a).Angle, half = (b - a).Length * 0.5f + 0.5f;
        if (j % 2 == 0) { A.Cap(a - d, b + d, 3.4f, Ink); A.Cap(a - d, b + d, 1.5f, SteelLt); return; }
        A.Oval(c, half + 1.6f, 3f, ang, Ink); A.Oval(c, half + 0.7f, 2.1f, ang, Steel); A.Oval(c, half - 0.6f, 0.9f, ang, Ink);
      }

      void Flail(int k, V2 hand, V2 dir, float punch)  // Look 3: a length of chain whipping from each fist, cracking out on the punch
      {
        if (Bottle && k == 1) return;
        float reach = 1.35f + 0.65f * punch;
        V2 a = hand, tipDir = V2.FromAngle(Facing - k * (2.3f - 2.2f * punch) + 0.15f * q);
        V2 prev = a;
        for (int j = 1; j <= 6; j++)
        {
          float u = j / 6f;
          V2 c = a + tipDir * (R * reach * u) + tipDir.Orthogonal() * (Mathf.Sin(u * 3.1f) * R * 0.28f * -k * (1f - punch));
          Link(prev, c, j);
          prev = c;
        }
        A.Circle(prev, 2.9f, Ink, 12); A.Circle(prev, 1.9f, SteelLt, 12);  // the padlock end
        if (punch > 0.5f) A.Arc(a, R * reach, 2.2f, Rgba.White.WithAlpha((punch - 0.5f) * 0.7f), 16, tipDir.Angle, -k * 0.9f);
      }

      void Pipe(V2 hand, float punch)  // Look 2: a length of pipe, swung across on the punch
      {
        V2 d = V2.FromAngle(Facing - 0.75f + 1.5f * punch);
        V2 a = hand - d * (R * 0.35f), b = hand + d * (R * 1.35f);
        if (punch > 0.4f) A.Arc(hand, R * 1.2f, 4f, Rgba.White.WithAlpha((punch - 0.4f) * 0.4f), 16, d.Angle, -0.9f);
        A.Cap(a, b, 5.6f, Ink); A.Cap(a, b, 3.2f, Steel);
        A.Line(a + d.Orthogonal() * 0.7f, b + d.Orthogonal() * 0.7f, 1f, SteelLt);
        A.Cap(b - d.Orthogonal() * 2.2f, b + d.Orthogonal() * 2.2f, 4.6f, Ink); A.Cap(b - d.Orthogonal() * 2f, b + d.Orthogonal() * 2f, 2.6f, new Rgba(0.72f, 0.42f, 0.25f));  // the rusty elbow
      }

      void Tray(V2 sh, V2 hand, V2 dir)  // Look 2: a mess tray strapped to the forearm
      {
        V2 c = V2.Lerp(sh, hand, 0.78f) - s * (R * 0.22f), n = dir.Orthogonal();
        V2 u = dir * (R * 0.62f), v = n * (R * 0.46f);
        A.Quad(c - u * 1.13f - v * 1.17f, c + u * 1.13f - v * 1.17f, c + u * 1.13f + v * 1.17f, c - u * 1.13f + v * 1.17f, Ink);
        A.Quad(c - u - v, c + u - v, c + u + v, c - u + v, Steel);
        A.Quad(c + u * 0.1f - v * 0.75f, c + u * 0.8f - v * 0.75f, c + u * 0.8f + v * 0.75f, c + u * 0.1f + v * 0.75f, new Rgba(0.45f, 0.49f, 0.56f));  // its compartments
        A.Quad(c - u * 0.8f - v * 0.75f, c - u * 0.1f - v * 0.75f, c - u * 0.1f - v * 0.05f, c - u * 0.8f - v * 0.05f, new Rgba(0.45f, 0.49f, 0.56f));
        A.Quad(c - u * 0.8f + v * 0.15f, c - u * 0.1f + v * 0.15f, c - u * 0.1f + v * 0.75f, c - u * 0.8f + v * 0.75f, new Rgba(0.45f, 0.49f, 0.56f));
        A.Line(c - u - v, c + u - v, 1.1f, SteelLt);
      }

      void Torso(float a, float b, float back)
      {
        V2 c = B(back, 0f);
        if (Neon)
        {
          A.Oval(c, R * a + 1.6f, R * b + 1.6f, Rot, Col);
          A.Oval(c, R * a - 0.2f, R * b - 0.2f, Rot, Slab);
          A.Line(B(back - a * 0.35f, -0.62f), B(back - a * 0.35f, 0.62f), 1.7f, Tee);  // the number band, lit
          A.Line(B(back - a * 0.72f, -0.4f), B(back - a * 0.72f, 0.4f), 1.1f, Col.WithAlpha(0.7f));
          return;
        }
        A.Oval(c, R * a + RioterInkW, R * b + RioterInkW, Rot, Ink);
        A.Oval(c, R * a, R * b, Rot, Dark);
        A.Oval(c + tf * (R * 0.07f), R * (a - 0.08f), R * (b - 0.05f), Rot, Col);
        for (int k = -1; k <= 1; k += 2)  // light on each shoulder
          A.Oval(B(back + 0.14f, k * b * 0.66f), R * 0.2f, R * 0.24f, Rot, Lit.WithAlpha(0.55f));
        if (Look == 1)
        {
          A.Cap(B(back - 0.3f, -0.5f), B(back - 0.3f, 0.5f), 4f, Tee);  // the number, stencilled
          for (int j = -2; j <= 2; j++) A.Line(B(back - 0.4f, j * 0.2f), B(back - 0.2f, j * 0.2f + 0.04f), j == 0 ? 0.9f : 1.5f, Ink);
          for (int k = -1; k <= 1; k += 2) A.Line(B(back - 0.42f, k * 0.72f), B(back + 0.36f, k * 0.74f), 1.7f, Ink.WithAlpha(0.75f));  // the seams
          A.Oval(B(0.12f, 0f), R * 0.5f, R * 0.52f, Rot, Tee);  // the T-shirt in the open collar
        }
        if (Look == 2)
        {
          A.Cap(B(back - 0.3f, -0.8f), B(back + 0.3f, 0.75f), 4.6f, Ink); A.Cap(B(back - 0.3f, -0.8f), B(back + 0.3f, 0.75f), 2.8f, new Rgba(0.42f, 0.29f, 0.2f));  // a belt across the chest
          V2 pad = B(back + 0.04f, 0.84f);  // half a tyre on the shoulder
          A.Oval(pad, R * 0.52f, R * 0.42f, Rot, Ink); A.Oval(pad, R * 0.44f, R * 0.34f, Rot, Rubber);
          for (int j = -2; j <= 2; j++) A.Line(pad + tf * (R * 0.16f * j) - ts * (R * 0.2f), pad + tf * (R * 0.16f * j) + ts * (R * 0.26f), 1.1f, new Rgba(0.42f, 0.42f, 0.47f));
        }
        if (Look == 3)
        {
          A.Cap(B(back - 0.36f, -0.62f), B(back + 0.12f, -0.2f), 2.2f, Ink); A.Cap(B(back + 0.12f, -0.62f), B(back - 0.36f, -0.2f), 2.2f, Ink);  // a sprayed X
          A.Cap(B(back - 0.36f, 0.24f), B(back + 0.1f, 0.68f), 2.2f, Ink); A.Cap(B(back + 0.1f, 0.24f), B(back - 0.36f, 0.68f), 2.2f, Ink);
        }
      }

      void Head(float at, float hr)
      {
        V2 h = B(at, 0f) + f * (R * 0.04f * q); float r = R * hr;
        if (Look == 3)  // the bandana's tails, streaming behind
          for (int k = -1; k <= 1; k += 2)
          {
            V2 a = h - f * (r * 0.95f), m = a - f * (r * 0.75f) + s * (r * (0.3f * k + 0.45f * p)), e = m - f * (r * (0.75f + 0.25f * k)) + s * (r * (0.15f * k - 0.5f * q));
            var red = k < 0 ? Red.Mix(Ink, 0.3f) : Red;
            A.Cap(a, m, 5.2f, Ink); A.Cap(m, e, 4.6f, Ink); A.Cap(a, m, 3.4f, red); A.Cap(m, e, 2.8f, red);
          }
        if (Neon)
        {
          A.Circle(h, r + 1.5f, Col, 24); A.Circle(h, r - 0.1f, Slab, 24);
          for (int k = -1; k <= 1; k += 2) A.Cap(h + f * (r * 0.5f) + s * (k * r * 0.22f), h + f * (r * 0.32f) + s * (k * r * 0.62f), 1.8f, new Rgba(1f, 0.95f, 0.8f));  // angry eyes
          return;
        }
        for (int k = -1; k <= 1; k += 2) { A.Circle(h + s * (k * r * 1f), r * 0.32f, Ink, 12); A.Circle(h + s * (k * r * 0.96f), r * 0.2f, Skin, 12); }  // ears
        A.Circle(h, r + RioterInkW, Ink, 24);
        A.Circle(h, r, Skin, 24);
        A.Circle(h + f * (r * 0.95f), r * 0.2f, Skin.Mix(Ink, 0.12f), 10);  // the nose
        if (Look == 1)
        {
          var hair = new Rgba(0.3f, 0.2f, 0.15f);
          if (Ball || Id % 3 == 0) { A.Circle(h - f * (r * 0.2f), r * 0.8f, new Rgba(0.55f, 0.42f, 0.34f, 0.65f), 24); A.Cap(h - f * (r * 0.5f) - s * (r * 0.3f), h - f * (r * 0.1f) - s * (r * 0.45f), 1.1f, new Rgba(0.75f, 0.35f, 0.3f)); }  // shaved, a scar
          else if (Id % 3 == 1) { A.Circle(h - f * (r * 0.2f), r * 0.8f, new Rgba(0.55f, 0.42f, 0.34f, 0.5f), 24); A.Cap(h - f * (r * 1.05f), h + f * (r * 0.45f), r * 0.55f + 1.6f, Ink); A.Cap(h - f * (r * 1.05f), h + f * (r * 0.45f), r * 0.55f, hair); }  // a mohawk
          else { A.Circle(h - f * (r * 0.24f), r * 0.86f, hair, 24); A.Circle(h - f * (r * 0.3f) - s * (r * 0.2f), r * 0.4f, hair.Mix(Rgba.White, 0.16f), 16); }
          Brow(h, r);
        }
        else if (Look == 2)
        {   // a dented mess pot for a helmet, its handle out behind
          A.Cap(h - f * (r * 0.9f), h - f * (r * 1.75f), 4f, Ink); A.Cap(h - f * (r * 0.9f), h - f * (r * 1.7f), 2.2f, Rubber);
          A.Circle(h - f * (r * 0.12f), r * 1.02f, Ink, 24); A.Circle(h - f * (r * 0.12f), r * 0.9f, Steel, 24);
          A.Circle(h - f * (r * 0.12f), r * 0.66f, new Rgba(0.52f, 0.57f, 0.64f), 24);
          A.Arc(h - f * (r * 0.12f), r * 0.78f, 1.2f, SteelLt, 16, Facing + 2.2f, 1.5f);
        }
        else
        {   // the red bandana over the head, knotted at the back
          A.Circle(h - f * (r * 0.14f), r * 0.9f, Red, 24);
          A.Circle(h - f * (r * 0.25f) - s * (r * 0.25f), r * 0.4f, Red.Mix(Rgba.White, 0.22f), 16);
A.Arc(h - f * (r * 0.14f), r * 0.68f, 1.1f, Tee.WithAlpha(0.8f), 20, Facing - 1.1f, 2.2f);  // its printed hem
          A.Circle(h - f * (r * 0.95f), r * 0.3f + 1f, Ink, 12); A.Circle(h - f * (r * 0.95f), r * 0.3f, Red, 12);
          Brow(h, r);
        }
      }

      void Brow(V2 h, float r)
      {
        for (int k = -1; k <= 1; k += 2) A.Cap(h + f * (r * 0.66f) + s * (k * r * 0.12f), h + f * (r * 0.74f) + s * (k * r * 0.56f), 1.5f, Ink);
      }

      void BottleOver()
      {
        float pu; V2 at = Hand(1, out pu);
        float ang = Cock ? Facing - MathX.Pi * 0.8f : Facing - MathX.Pi * 0.12f;
        V2 c = at + V2.FromAngle(ang) * (R * 0.42f);
        A.Circle(c, R * 0.8f, BottleTell.WithAlpha(Cock ? 0.26f : 0.16f), 24); A.Circle(c, R * 0.5f, BottleTell.WithAlpha(0.2f), 24);
        A.DrawBottle(c, ang, R * 1.05f);
        for (int j = -1; j <= 1; j++)  // its fingers round the neck
          A.Circle(at + V2.FromAngle(ang) * (j * 1.7f), 1.5f, Neon ? Col : Skin, 10);
      }

      void IronBall()
      {
        float sway = Mathf.Sin(T * 4.5f + Id) * 0.5f, br = R * 0.62f;
        V2 ankle = P(-0.6f, 0.4f), ball = P(-2.5f, 0.9f * sway);
        A.Line(ball, ball - f * (R * 1.1f), br * 1.1f, new Rgba(0f, 0f, 0f, 0.16f));  // the groove it scrapes
        V2 cp = ankle;
        for (int j = 1; j <= 7; j++)
        {
          float u = j / 7f; V2 c = V2.Lerp(ankle, ball, u) + s * (Mathf.Sin(u * MathX.Pi) * R * 0.3f * -sway);
          if (Neon) { A.Arc(c, 2f, 2.4f, Slab, 14); A.Arc(c, 2f, 1.2f, Col, 14); }
          else Link(cp, c, j);
          cp = c;
        }
        A.Circle(ball + new V2(2f, 3f), br + 1f, new Rgba(0f, 0f, 0f, 0.35f), 32);
        A.Circle(ball, br + 1.6f, Neon ? Col : Ink, 32);
        A.Circle(ball, br, Neon ? Slab : RioterIron, 32);
        if (!Neon) { A.Circle(ball - f * 1f - s * 1f, br * 0.72f, new Rgba(0.37f, 0.38f, 0.44f), 24); A.Circle(ball - f * 2.4f - s * 2.2f, br * 0.24f, SteelLt.WithAlpha(0.85f), 14); }
        A.Arc(ball, br * 0.62f, 1.2f, Neon ? Tee : Ink.WithAlpha(0.6f), 24, Facing + 0.4f, 2.3f);
        A.Arc(ankle, R * 0.24f, 3.2f, Ink, 20); A.Arc(ankle, R * 0.24f, 1.8f, Steel, 20);
      }

      void Hunched()
      {
        for (int k = -1; k <= 1; k += 2)
        {
          V2 sh = P(0.05f, k * 0.66f), hand = P(1.02f + 0.24f * k * p, k * 0.5f);
          Rgba edge = Neon ? Col : Ink;
          A.Cap(sh, hand, 7.2f, edge); A.Cap(sh, hand, 4.7f, Neon ? Slab : Skin); if (!Neon) A.Cap(sh, V2.Lerp(sh, hand, 0.45f), 5f, Col);
          A.Circle(hand, R * 0.23f + 1.4f, edge, 20); A.Circle(hand, R * 0.23f, Neon ? Slab.Mix(Col, 0.35f) : Look == 3 ? Tee : Skin, 20);
          V2 d = (hand - sh).Normalized(), n = d.Orthogonal() * 3f, w = hand - d * 4.2f;
          A.Line(w - n, w + n, 3.2f, Ink); A.Line(w - n, w + n, 1.9f, Steel);
        }
        Torso(0.8f, 0.8f, -0.05f);
        Head(0.5f, 0.36f);
      }
    }
  }
}
