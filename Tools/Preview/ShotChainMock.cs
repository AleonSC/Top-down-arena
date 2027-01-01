using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// CHAINMOCK=<look>[,<every>] (GPU=1 VIEW=3d; chainmock.sh runs it): the Chain Light's rework acted out by the real figure, ally and enemies in the real arena, with the game's 3D
// draw code (Docs/ChainLightRework.md says what each look is). A mockup: no rules are played. Fire: ring, live, glass. Alt: shackle, trip, wheel, anchor. today, today-alt: the game's own.
// The game has nothing of it: chainmock.sh compiles copies of three of its files that call DrawChainMock, ClPlay and ClNoRod. Light comes from ShotOrbMock.cs's pieces (Ro...).
namespace Arena {
  /// One look: the body's poses (SpellClips.cs's language), when it stops and shakes, who stands where.
  public class ClMock {
    public string Body; public float End, Zoom = 2.95f; public float[] Stops = new float[0], Shakes = new float[0], Heals = new float[0];  // time, seconds held; time, px; when the ally is healed
    public V2 Look, Ally; public V2[] Foes; public Func<float, V2> Way = t => V2.Zero; public Func<float, float> Aim = t => 0f;
  }
  public partial class ArenaApp {
    public static string clLook; public static float clT; public static V2 clHome; static KtClip clClip; const float ClRod = 19f;
    public static ClMock ClNow => clLook != null && ClMocks.ContainsKey(clLook) ? ClMocks[clLook] : null;
    static readonly V2 ClPin = new V2(300f, -44f), ClDrop = new V2(222f, -2f);
    public static readonly Dictionary<string, ClMock> ClMocks = new Dictionary<string, ClMock> {
      ["ring"] = new ClMock { End = 2.35f, Look = new V2(150f, -8f), Ally = new V2(138f, 70f), Foes = new[] { new V2(165f, -36f), new V2(240f, -58f), new V2(226f, 50f), new V2(292f, 0f) },
        Stops = new[] { 0.27f, 0.03f, 0.79f, 0.03f, 1.41f, 0.08f }, Shakes = new[] { 0.27f, 2f, 0.33f, 2f, 0.79f, 2f, 0.85f, 2f, 1.38f, 9f }, Heals = new[] { 0.72f, 1.4f },
        Body = "h 0 14 11 23,.1 2 16 44,.2 25 4 28,.32 23 0 26,.5 8 -12 36,.64 24 7 28,.78 21 12 28,1 24 2 32,1.12 25 0 32,1.24 6 18 26,1.38 -6 18 36,1.75 -4 18 34,2.15 14 11 23|b 0 -8 38,.1 20 98,.2 -4 0,.32 -12 4,.5 -100 24,.64 6 2,.78 24 6,1 0 8,1.12 0 4,1.24 40 24,1.38 76 62,1.75 66 60,2.15 -8 38"
          + "|l 0 6 -13 21,.1 14 -8 28,.2 0 -19 24,.5 6 -12 28,.64 4 -19 24,1 20 -3 30,1.12 23 -3 30,1.24 10 6 24,1.38 0 10 28,1.75 1 10 27,2.15 6 -13 21|w 0 -7,.1 26,.2 -26,.5 -42,.64 22,1 -14,1.12 -18,1.24 40,1.38 56,1.75 50,2.15 -7|n 0 3,.1 -8,.2 20,.5 4,.64 18,1.12 26,1.24 0,1.38 -18,1.75 -12,2.15 3"
          + "|c 0 1.5,.1 1,.2 6,.5 3,.64 6,1.12 9,1.38 10,1.75 8,2.15 1.5|R 0 0 6,.1 -5 7,.2 -7 8,.5 -2 7,.64 9 8,1.12 8 8,1.38 -13 8,1.75 -13 8,2.15 0 6|L 0 4 -6,.2 9 -7,.5 5 -7,.64 -8 -7,1.12 -9 -7,1.38 8 -8,1.75 8 -8,2.15 4 -6|B 0 0 3,1 0 -1,1.75 0 -1,2.1 0 3|e 0 .2,.1 1,1.5 1,2 .2|g .1 10,.2 0,1.38 16,2 0" },
      ["live"] = new ClMock { End = 3f, Look = new V2(140f, -2f), Ally = new V2(126f, 66f), Foes = new[] { new V2(150f, -24f), new V2(214f, -56f), new V2(266f, 0f), new V2(220f, 56f) },
        Stops = new[] { 2.45f, 0.07f }, Shakes = new[] { 0.22f, 3f, 0.6f, 2f, 0.95f, 2f, 1.3f, 3f, 1.65f, 3f, 2.14f, 3f, 2.2f, 3f, 2.3f, 4f, 2.42f, 9f }, Heals = new[] { 0.95f, 1.45f, 1.95f, 2.25f },
        Body = "h 0 14 11 23,.1 4 15 40,.2 26 3 29,.34 21 4 27,1.85 20 4 26,2 3 9 52,2.1 25 3 24,2.5 23 4 22,2.9 14 11 23|b 0 -8 38,.1 10 92,.2 0 2,.34 0 5,1.85 0 6,2 10 108,2.1 0 -12,2.5 0 -14,2.9 -8 38|l 0 6 -13 21,.1 12 -10 30,.2 14 -4 24,.34 13 1 23,1.85 12 1 22,2 2 1 47,2.1 15 0 24,2.5 13 1 21,2.9 6 -13 21"
          + "|w 0 -7,.1 22,.2 -18,.34 -8,1.85 -6,2 16,2.1 -20,2.5 -16,2.9 -7|n 0 3,.1 -8,.2 24,.34 15,1 19,1.85 24,2 -20,2.1 34,2.5 28,2.9 3|c 0 1.5,.2 7,.34 7,1.85 10,2 -1,2.1 11,2.5 9,2.9 1.5|u 1.86 0,2 5,2.09 0|R 0 0 6,.2 -10 8,2 -8 8,2.1 9 9,2.6 9 9,2.9 0 6|L 0 4 -6,.2 9 -7,2 8 -7,2.1 -10 -8,2.6 -10 -8,2.9 4 -6"
          + "|B 0 0 3,.2 0 -1,2.6 0 -1,2.85 0 3|e 0 .2,.1 1,2.4 1,2.8 .2|g .34 -4,2 20,2.1 -6,2.9 0|s .34 0,.5 1.5,.6 -1.5,.7 1.5,.8 -1.5,.9 2,1 -2,1.1 2,1.2 -2,1.3 2.5,1.4 -2.5,1.5 2.5,1.6 -3,1.7 3,1.8 -3,1.9 0" },
      ["glass"] = new ClMock { End = 2.5f, Look = new V2(165f, -6f), Ally = new V2(104f, 62f), Foes = new[] { new V2(132f, -62f), new V2(178f, 4f), new V2(262f, -14f), new V2(222f, 74f) },
        Stops = new[] { 1.545f, 0.08f }, Shakes = new[] { 0.2f, 2f, 1.5f, 9f, 1.58f, 4f }, Heals = new[] { 0.35f, 0.7f },
        Body = "h 0 14 11 23,.1 8 12 30,.2 23 5 30,.8 22 4 30,1.3 16 5 30,1.46 13 6 30,1.54 26 3 30,1.62 8 9 38,1.95 10 10 34,2.3 14 11 23|b 0 -8 38,.1 -4 80,.2 0 24,.8 0 12,1.3 0 2,1.46 0 0,1.54 0 0,1.62 4 48,1.95 0 40,2.3 -8 38|l 0 6 -13 21,.1 10 -6 32,.2 21 -7 33,.8 20 -4 32,1.3 15 -2 30,1.46 12 -1 30,1.54 24 -3 30,1.62 4 -14 32,1.95 6 -14 28,2.3 6 -13 21"
          + "|w 0 -7,.2 0,1.46 14,1.54 -14,1.62 18,1.95 10,2.3 -7|n 0 3,.1 -6,.2 10,.8 14,1.46 20,1.54 24,1.62 -20,1.95 -10,2.3 3|c 0 1.5,.2 4,1.46 10,1.54 8,1.62 7,2.3 1.5|R 0 0 6,.2 -7 8,1.46 -8 8,1.62 -13 8,2.3 0 6|L 0 4 -6,.2 7 -7,1.46 9 -7,1.62 5 -8,2.3 4 -6|B 0 0 3,.2 0 1,1.6 0 1,2.2 0 3|e 0 .2,.2 1,1.6 1,2.2 .2|E 0 .2,.2 1,1.6 1,2 .1|g .2 0,1.62 12,2.3 0",
        Way = t => new V2(-16f * RoOut(t, 1.52f, 1.7f), 0f) },
      ["shackle"] = new ClMock { End = 2.45f, Look = new V2(18f, -6f), Ally = new V2(-34f, -76f), Foes = new[] { new V2(112f, -56f), new V2(146f, 22f), new V2(52f, 78f), new V2(-84f, 52f), new V2(-118f, -26f) },
        Stops = new[] { 0.45f, 0.07f, 1.55f, 0.07f }, Shakes = new[] { 0.42f, 8f, 1.52f, 8f }, Heals = new[] { 0.5f, 1.55f },
        Body = "h 0 14 11 23,.1 13 11 17,.27 7 4 55,.35 9 3 56,.42 18 2 25,1.35 17 2 23,1.46 15 3 22,1.56 9 12 54,1.85 8 13 52,2.25 14 11 23|b 0 -8 38,.1 -10 20,.27 0 -60,.35 0 -76,.42 0 -84,1.46 0 -80,1.52 10 20,1.56 6 92,1.85 4 88,2.25 -8 38|l 0 6 -13 21,.1 11 -10 17,.27 7 -3 56,.35 9 -2 57,.42 17 -3 29,1.46 15 -3 26,1.56 2 -20 40,1.85 2 -20 38,2.25 6 -13 21"
          + "|u .1 0,.27 22,.34 20,.42 0,1.46 0,1.56 4,1.66 0|c 0 1.5,.1 11,.27 -2,.42 12,1.35 11,1.46 13,1.56 -1,1.85 1,2.25 1.5|n 0 3,.1 24,.27 -18,.42 42,1.46 46,1.56 -16,1.85 -10,2.25 3|w 1.46 0,1.56 14,2.25 -7|R 0 0 6,.27 -6 6 6,.42 9 10 0,1.5 9 10,2.25 0 6|L 0 4 -6,.27 2 -6 9,.42 -9 -9 0,1.5 -9 -9,2.25 4 -6"
          + "|B 0 0 3,.2 0 -1,1.48 0 -1,1.56 0 0,2.2 0 3|e 0 .2,.1 1,1.7 1,2.2 .2|E 1.5 0,1.56 1,1.9 .6,2.2 0|g .1 -10,.27 14,.42 -18,1.46 -14,1.56 20,2.25 0" },
      ["trip"] = new ClMock { End = 2.35f, Look = new V2(150f, 6f), Ally = new V2(66f, 34f), Foes = new[] { new V2(122f, 20f), new V2(180f, 14f), new V2(232f, 2f) }, Aim = t => Mathf.Atan2(ClPin.Y - ClWalk(t).Y, ClPin.X - ClWalk(t).X), Way = ClWalk,
        Stops = new[] { 0.4f, 0.04f, 1.66f, 0.04f }, Shakes = new[] { 0.4f, 5f, 0.79f, 2f, 0.9f, 3f, 1.02f, 3f, 1.66f, 5f }, Heals = new[] { 0.72f, 1.6f },
        Body = "h 0 14 11 23,.1 -8 18 44,.16 -10 18 46,.23 26 4 38,.36 22 2 28,.5 16 9 27,1.1 16 9 27,1.28 24 4 30,1.4 2 15 30,1.6 20 9 32,1.68 10 14 34,1.9 13 12 28,2.2 14 11 23|b 0 -8 38,.1 0 10,.23 0 0,.36 0 0,1.6 0 20,1.68 10 80,1.9 -4 50,2.2 -8 38|l 0 6 -13 21,.1 22 -6 34,.23 -4 -18 24,.5 20 -2 27,1.1 20 -2 27,1.28 24 -2 30,1.4 8 3 29,1.6 8 -14 26,2.2 6 -13 21"
          + "|w 0 -7,.14 46,.23 -40,.36 -34,.5 6,1.1 10,1.28 -12,1.4 40,1.6 -12,1.68 14,2.2 -7|n 0 3,.14 -14,.23 30,.36 24,.5 12,1.1 14,1.28 20,1.4 -14,1.6 4,2.2 3|c 0 1.5,.14 5,.23 7,.5 4,1.28 8,1.4 9,1.6 3,2.2 1.5|R .14 -8 7,.23 9 8,.45 0 6,1.2 0 6,1.4 -11 8,1.7 0 6|L .14 8 -7,.23 -9 -7,.45 4 -6,1.2 4 -6,1.4 9 -8,1.7 4 -6|B 0 0 3,.45 0 -1,1.45 0 -1,1.6 0 3|e 0 .2,.1 1,1.7 1,2.1 .2" },
      ["wheel"] = new ClMock { End = 2.35f, Look = new V2(10f, -6f), Ally = new V2(-34f, 50f), Foes = new[] { new V2(92f, -44f), new V2(100f, 40f), new V2(-84f, -58f), new V2(16f, -102f) },
        Stops = new[] { 1.37f, 0.07f }, Shakes = new[] { 0.34f, 2f, 0.6f, 2f, 0.86f, 2f, 1.34f, 8f }, Heals = new[] { 0.5f, 0.85f, 1.36f },
        Body = "h 0 14 11 23,.14 4 20 26,.24 16 20 30,1.1 16 20 31,1.22 4 6 56,1.34 24 3 20,1.7 22 4 19,2.15 14 11 23|b 0 -8 38,.14 70 10,.24 40 4,1.1 40 6,1.22 0 112,1.34 0 -18,1.7 0 -18,2.15 -8 38|l 0 6 -13 21,.14 16 -6 24,.24 -4 -22 31,1.1 -4 -22 31,1.22 6 -4 52,1.34 15 -2 20,1.7 13 -2 19,2.15 6 -13 21"
          + "|y 0 0,.14 30,.24 -40,1.1 -1060,1.2 -1080|w 0 -7,.14 30,.24 -20,1.1 -20,1.22 0,2.15 -7|n 0 3,.14 8,.24 10,1.1 8,1.22 -18,1.34 36,1.7 30,2.15 3|c 0 1.5,.14 9,.24 5,1.1 4,1.22 -1,1.34 11,1.7 9,2.15 1.5|u .2 0,.3 3,1.1 4,1.22 10,1.34 0|R .14 -6 9,.3 -4 9 3,1.1 -4 9 3,1.34 9 9 0,1.7 9 9,2.15 0 6|L .14 8 -8,.3 6 -6 0,1.1 6 -6 0,1.34 -9 -8 0,1.7 -9 -8,2.15 4 -6|B 0 0 3,1.15 0 -1,1.8 0 -1,2.1 0 3|e 0 .2,.14 1,1.5 1,2 .2" },
      ["anchor"] = new ClMock { End = 2.6f, Zoom = 2.75f, Look = new V2(140f, -36f), Ally = new V2(44f, 84f), Foes = new[] { new V2(172f, -50f), new V2(262f, -38f), new V2(262f, 40f), new V2(184f, 44f) },
        Stops = new[] { 0.75f, 0.1f, 1.65f, 0.05f }, Shakes = new[] { 0.72f, 11f, 1.32f, 3f, 1.62f, 6f }, Heals = new[] { 0.76f, 1.55f },
        Body = "h 0 14 11 23,.08 12 12 16,.2 6 9 57,.48 4 9 57,.56 8 6 56,.72 22 4 20,.95 20 4 21,1.18 25 2 30,1.28 26 1 29,1.46 2 15 25,1.62 -6 17 32,1.95 -4 17 32,2.35 14 11 23|b 0 -8 38,.08 -8 10,.2 0 88,.48 0 92,.56 0 80,.72 0 -24,.95 0 -6,1.28 0 6,1.46 30 24,1.62 70 50,1.95 66 50,2.35 -8 38|l 0 6 -13 21,.08 11 -9 17,.2 5 -4 50,.48 4 -3 51,.56 8 -3 52,.72 17 -3 18,.95 17 -2 21,1.18 22 -3 30,1.28 23 -3 29,1.46 8 5 24,1.62 0 9 27,1.95 1 9 27,2.35 6 -13 21"
          + "|c 0 1.5,.08 10,.2 -2,.5 -1,.72 12,.95 9,1.28 9,1.46 11,1.62 10,1.95 8,2.35 1.5|n 0 3,.08 22,.2 -14,.5 -18,.72 40,.95 24,1.28 26,1.46 -6,1.62 -20,1.95 -14,2.35 3|w 0 -7,.2 0,.72 -6,1.28 -18,1.46 30,1.62 54,1.95 48,2.35 -7|g .08 -6,.2 28,.5 26,.72 -6,1.62 12,2.35 0|u .5 0,.6 7,.72 0|R 0 0 6,.72 9 9,1.28 8 8,1.5 -12 8,1.95 -12 8,2.35 0 6|L 0 4 -6,.72 -9 -8,1.28 -9 -7,1.5 9 -8,1.95 9 -8,2.35 4 -6"
          + "|B 0 0 3,.18 0 -1,2 0 -1,2.3 0 3|e 0 .2,.1 1,1.8 1,2.2 .2" },
      ["today"] = new ClMock { End = 1.9f, Look = new V2(150f, -8f), Ally = new V2(104f, 74f), Foes = new[] { new V2(165f, -36f), new V2(240f, -58f), new V2(226f, 50f), new V2(292f, 0f) } },
      ["today-alt"] = new ClMock { End = 2.6f, Look = new V2(150f, -8f), Ally = new V2(104f, 74f), Foes = new[] { new V2(165f, -36f), new V2(240f, -58f), new V2(226f, 50f), new V2(292f, 0f) } } };
    static V2 ClWalk(float t) => new V2(26f * RoS(t, 0.5f, 1.12f), 108f * RoS(t, 0.5f, 1.12f));

    /// SpellMoves.cs, in place of CmWatch: this look's move, at its own time.
    bool ClPlay(Player p, CmBody b, float now) {
      var m = ClNow; if (m == null || m.Body == null || p.Weapon.Id != WeaponId.ChainLight) return false;
      if (clClip == null) clClip = new KtClip(CmBoth(m.Body));
      b.Clip = clClip; b.El = CmEl.Light; b.Move = CmMove.LightCast; b.Cast = false; b.At = now - clT; b.Out = 0.3f; b.Hold = CmHold.None; Array.Copy(b.Rest, b.From, KtN); return true;
    }
    /// HeldWeaponsBlender.cs: the rod has left its hand.
    static bool ClNoRod => clLook == "trip" && clT > 0.23f && clT < 1.6f;
    /// A place on the rod at `t`: `along` 0 the hand, ClRod its head.
    Vector3 ClAt(float t, float along = ClRod) {
      var m = ClNow; if (clClip == null) clClip = new KtClip(CmBoth(m.Body)); var v = new float[KtN]; var rest = CmCarries[WeaponId.ChainLight].Rest; for (int k = 0; k < KtN; k++) v[k] = clClip.At(k, t, rest.At(k, 0f, 0f));
      Vector3 sh = new Vector3(0f, CmShoulder.y, CmShoulder.z), d = KtV(v, KtHand) - sh; if (d.magnitude > 28f) d = d.normalized * 28f;
      return KtAt(v, clHome + m.Way(t), m.Aim(t), HammerUnit(game.Me), sh + d + KtWay(v[KtBlade], v[KtBlade + 1]) * along);
    }

    // ---- where the enemies are
    static Vector3 ClFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.5f) => RoFly(at, by, t, t0, high, over);
    static float ClHalf(float t) => Mathf.Lerp(0.72f, 0.1f, RoS(t, 0.3f, 1.4f)); static float ClReach(float t) => Mathf.Lerp(230f, 345f, RoS(t, 0.3f, 1.4f)) * RoOut(t, 0.18f, 0.34f);
    static V2 ClAnchorAt(float t) => ClDrop - new V2(128f * RoS(t, 1.3f, 1.62f), 0f);
    static readonly float[] ClJoin = { 0.22f, 0.6f, 1.3f, 1.65f };
    public static Vector3 ClFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = ClNow.Foes[k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); }; Func<V2, V2> from = c => (s - c).Length < 1f ? new V2(1f, 0f) : (s - c).Normalized();
      switch (clLook) {
        case "ring": { float[][] on = { new[] { 0.27f, 0.91f }, new[] { 0.33f, 0.87f }, new[] { 0.79f }, new[] { 0.85f } }; foreach (float h in on[k]) { hit(h); p.x += 6f * RoOut(t, h, h + 0.12f); } V2 c = new V2(222f, -4f), d = new V2(p.x, p.y) - c; float q = RoS(t, 1.16f, 1.38f) * 0.72f; p.x = c.X + d.X * (1f - q); p.y = c.Y + d.Y * (1f - q); p.z = 14f * Mathf.Sin(MathX.Pi * RoL(t, 1.16f, 1.38f)); stun = t > 0.91f; hit(1.38f); if (t > 1.38f) p = ClFly(p, from(c) * 62f, t, 1.38f, 46f); break; }
        case "live": { float j = ClJoin[k], end = new[] { 2.14f, 2.2f, 2.3f, 2.42f }[k]; hit(j); if (t > j && t < end) { if (MathX.Fmod(t - j, 0.2f) < 0.06f) fl = 0f; p.x += 1.5f * Mathf.Sin(t * 47f + k * 2f); p.y += 1.2f * Mathf.Cos(t * 41f + k); stun = true; } hit(end); if (t > end) p = ClFly(p, from(new V2(150f, 0f)) * 44f, t, end, 40f); break; }
        case "glass": { float an = Mathf.Abs(Mathf.Atan2(s.Y, s.X)); bool lit = t > 0.3f && t < 1.46f && an < ClHalf(t) + 0.04f && s.Length < ClReach(t) + 10f; float beat = Mathf.Lerp(0.3f, 0.1f, RoL(t, 0.3f, 1.4f)); if (lit && MathX.Fmod(t + k * 0.03f, beat) < 0.05f) fl = 0f; float h = k == 1 || k == 2 ? 1.5f : 1.58f; hit(h); p = ClFly(p, k == 1 || k == 2 ? new V2(74f, 0f) : from(new V2(180f, 0f)) * 40f, t, h, k == 1 || k == 2 ? 46f : 26f); break; }
        case "shackle": { float at = 0.44f + s.Length / 1100f; hit(at); stun = t > at && t < 1.6f; if (t > at && t < 1.52f) { p = ClFly(p, s.Normalized() * -12f, t, at, 9f, 0.2f); p.x += 1.7f * Mathf.Sin(t * 33f + k * 2f); p.y += 1.4f * Mathf.Cos(t * 29f + k * 3f); } else if (t >= 1.52f) { p.x -= s.Normalized().X * 12f; p.y -= s.Normalized().Y * 12f; hit(1.52f); p = ClFly(p, s.Normalized() * 40f, t, 1.52f, 44f); } break; }
        case "trip": { float at = ClCross(s); hit(at); V2 way = new V2(0.1f, 1f); p = ClFly(p, way * 34f, t, at, 34f, 0.55f); stun = t > at; if (k > 0) { hit(1.42f + 0.05f * (3 - k)); } break; }
        case "wheel": { float a0 = 0.3f + 0.09f * k; for (int n = 0; n < 3; n++) { float h = a0 + 0.27f * n; if (h < 1.1f) { hit(h); V2 d = s.Normalized() * 15f * RoOut(t, h, h + 0.14f); p.x += d.X; p.y += d.Y; } } hit(1.34f); p = ClFly(p, s.Normalized() * 46f, t, 1.34f, 40f); stun = t > 1.34f; break; }
        case "anchor": { hit(0.72f); V2 c = ClDrop; p = ClFly(p, from(c) * -14f, t, 0.72f, 30f, 0.45f); stun = t > 0.72f; float drag = 128f * RoS(t, 1.3f, 1.62f); if (drag > 0f) { float mine = Mathf.Max(0f, drag - Mathf.Max(0f, c.X - 14f - s.X) * 0.4f); p.x -= mine; p.y = Mathf.Lerp(p.y, c.Y + (p.y - c.Y) * 0.6f, drag / 128f); p.z = 5f * Mathf.Abs(Mathf.Sin(t * 20f + k)) * (drag < 127f ? 1f : 0f); if (MathX.Fmod(t, 0.1f) < 0.04f && drag < 127f) fl = 0f; } hit(1.62f); p = ClFly(p, new V2(-20f, from(c).Y * 16f), t, 1.62f, 24f, 0.4f); break; }
      }
      flash = fl < 0.1f; return p;
    }
    /// When the trip line, from your hand to the rod, reaches `s`.
    static float ClCross(V2 s) { for (float t = 0.5f; t < 1.12f; t += 0.005f) { V2 a = ClWalk(t); float u = (s.X - a.X) / (ClPin.X - a.X); if (a.Y + (ClPin.Y - a.Y) * u >= s.Y) return t; } return 1.12f; }
    Vector3 ClBody(int k, float t, float z = 24f) { bool f, s; Vector3 p = ClFoe(k, t, out f, out s); return new Vector3(clHome.X + p.x, clHome.Y + p.y, p.z + z); }

    // ---- the chain
    static readonly Vector3 ClNrm = new Vector3(0f, 0.8f, 0.6f);
    /// Links of light along `way` (0 to 1), about `len` px long: a flat one, one on its edge, and so on. `slide` runs them along.
    void ClChain(Func<float, Vector3> way, float len, float size, float a, float slide = 0f) {
      if (a <= 0.01f || len < 2f) return; float pitch = size * 1.55f; int n = Mathf.Max(1, Mathf.CeilToInt(len / pitch)); float off = MathX.Fmod(slide / pitch, 2f); if (off < 0f) off += 2f;
      int g = Mathf.Max(2, n / 2); Vector3 q = way(0f); for (int i = 1; i <= g; i++) { Vector3 p = way(i / (float)g); EfStick(q, p, size * 2.3f, size * 2.3f, RoMid.WithAlpha(0.14f * a), RoMid.WithAlpha(0.14f * a)); EfStick(q, p, size * 1.1f, size * 1.1f, RoHot.WithAlpha(0.3f * a), RoHot.WithAlpha(0.3f * a)); q = p; }
      Rgba edge = new Rgba(1f, 0.8f, 0.3f, a), core = new Rgba(1f, 0.99f, 0.88f, a);
      for (int i = -2; i < n; i++) {
        float u = (i + off + 0.5f) * pitch / len; if (u < 0f || u > 1f) continue; float e = 0.5f * pitch / len; Vector3 c = way(u), d = way(Mathf.Min(1f, u + e)) - way(Mathf.Max(0f, u - e)); if (d.sqrMagnitude < 0.01f) continue; d = d.normalized; Vector3 side = Vector3.Cross(d, ClNrm); side = side.sqrMagnitude < 0.01f ? new Vector3(1f, 0f, 0f) : side.normalized;
        float L = size * 1.02f, w = size * 0.5f, th = size * 0.3f;
        if (((i % 2) + 2) % 2 == 0) { Vector3 s = side * w, m = d * (L * 0.55f), t0 = d * L, h = side * (w * 0.5f);
          for (int k = -1; k <= 1; k += 2) { EfStick(c - m + s * k, c + m + s * k, th, th, edge, edge); EfStick(c + m + s * k, c + t0 + h * k, th, th, edge, core); EfStick(c - m + s * k, c - t0 + h * k, th, th, edge, core); EfStick(c + t0 * k - h, c + t0 * k + h, th, th, core, core); EfStick(c - m + s * k, c + m + s * k, th * 0.45f, th * 0.45f, core, core); } }
        else { EfStick(c - d * L, c + d * L, th * 1.5f, th * 1.5f, edge, edge); EfStick(c - d * (L * 0.9f), c + d * (L * 0.9f), th * 0.75f, th * 0.75f, core, core); }
      }
    }
    /// A chain between two places: `sag` px of slack, `buzz` px of shaking, `bow` px to the side.
    void ClSpan(Vector3 a, Vector3 b, float size, float al, float sag = 0f, float buzz = 0f, float bow = 0f, float slide = 0f) {
      Vector3 d = b - a; float len = d.magnitude + sag * 0.7f; Vector3 side = new Vector3(-d.y, d.x, 0f).normalized; float t = clT;
      ClChain(u => { float m = Mathf.Sin(MathX.Pi * u); Vector3 p = a + d * u + side * (bow * m + buzz * m * Mathf.Sin(u * 19f - t * 61f)); p.z += -sag * m + buzz * 0.8f * m * Mathf.Sin(u * 15f + t * 53f); p.z = Mathf.Max(2.5f, p.z); return p; }, len, size, al, slide);
    }
    /// The same, shot out from `a` between t0 and t1, its end flying ahead.
    void ClShoot(Vector3 a, Vector3 b, float t, float t0, float t1, float size, float al, float bow = 0f, float sag = 0f, float buzz = 0f) {
      if (t < t0) return; float k = RoL(t, t0, t1); Vector3 e = Vector3.Lerp(a, b, k); ClSpan(a, e, size, al, sag * k, buzz + 5f * (1f - k), bow * k); if (k < 1f) { EfPuff(RoXY(e), e.z, size * 2.2f, RoHot.WithAlpha(0.9f)); RoPop(e, size * 1.6f, 0.04f); }
    }
    /// A light running along a chain, `u` of its way.
    void ClPulse(Vector3 a, Vector3 b, float u, float r, float al = 1f) { if (u <= 0f || u >= 1f) return; Vector3 p = Vector3.Lerp(a, b, u), q = Vector3.Lerp(a, b, Mathf.Max(0f, u - 0.16f)); EfStick(q, p, 1f, r * 1.5f, RoMid.WithAlpha(0f), RoCore.WithAlpha(0.95f * al)); EfPuff(RoXY(p), p.z, r * 1.7f, RoHot.WithAlpha(0.9f * al)); }
    /// A turn of chain round someone.
    void ClWrap(Vector3 mid, float r, float size, float turn, float tip, float al, float part = 1f) { float ct = Mathf.Cos(tip), st = Mathf.Sin(tip); V2 u = V2.FromAngle(turn), v = u.Orthogonal(); ClChain(q => { float an = q * MathX.Tau * part; V2 f = u * (Mathf.Cos(an) * r) + v * (Mathf.Sin(an) * r * ct); return new Vector3(mid.x + f.X, mid.y + f.Y, Mathf.Max(2f, mid.z + Mathf.Sin(an) * r * st)); }, MathX.Tau * r * part, size, al); }
    /// The rod's head alight.
    void ClHead(float t, float r, float a) { if (a <= 0f) return; Vector3 p = ClAt(t); EfPuff(RoXY(p), p.z, r * 1.9f, RoMid.WithAlpha(0.5f * a)); EfPuff(RoXY(p), p.z, r, RoCore.WithAlpha(0.95f * a)); for (int i = 0; i < 4; i++) { int s = Mathf.FloorToInt(t * 22f) * 7 + i * 13; Vector3 d = RoFace(RoH(s) * MathX.Tau) * (r * (1.1f + 1.3f * RoH(s + 1))), m = d * 0.5f + RoFace(RoH(s + 2) * MathX.Tau) * (r * 0.4f); EfStick(p, p + m, 1.6f, 1.3f, RoCore.WithAlpha(a), RoHot.WithAlpha(a)); EfStick(p + m, p + d, 1.3f, 0.4f, RoHot.WithAlpha(a), RoHot.WithAlpha(0.3f * a)); } }
    /// Where the rod's head has been: the sweep of a cast.
    void ClSwing(float t, float t0, float t1, float w) { if (t < t0 || t > t1 + 0.12f) return; RoTrail(q => ClAt(Mathf.Min(q, t1)), t, t0, 0.1f, w); }
    /// Links flying apart.
    void ClShatter(Vector3 at, float age, int seed, int n, float far) { if (age < 0f || age > 0.6f) return; float k = age / 0.6f; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); Vector3 p = at + new Vector3(d.X, d.Y, 0f) * (far * (0.4f + 0.8f * RoH(i + seed + 9)) * RoOut(k, 0f, 1f)); p.z = Mathf.Max(2f, at.z + 60f * RoH(i + seed + 19) * k * 2f - 90f * k * k); float an = RoH(i + seed + 29) * 6f + age * 14f; Vector3 e = RoFace(an) * 5f; ClChain(u => p + e * (2f * u - 1f), 10f, 5.5f, 1f - k); } }
    void ClFloorGlow(V2 a, V2 b, float w, float al) {
      EfBegin((a + b) * 0.5f); EfDown(); V2 d = (b - a).Normalized(), n = d.Orthogonal() * w; float len = (b - a).Length, cap = Mathf.Min(w * 1.2f, len * 0.45f); var at = new[] { a - d * (w * 0.3f), a + d * cap, b - d * cap, b + d * (w * 0.3f) }; var lit = new[] { 0f, 1f, 1f, 0f }; Rgba o = RoMid.WithAlpha(0f);
      for (int i = 0; i < 3; i++) { Rgba c0 = RoMid.WithAlpha(al * lit[i]), c1 = RoMid.WithAlpha(al * lit[i + 1]); VQuad(at[i], c0, at[i + 1], c1, at[i + 1] + n, o, at[i] + n, o); VQuad(at[i], c0, at[i + 1], c1, at[i + 1] - n, o, at[i] - n, o); } EfUp(); EfEnd();
    }

    // ---- Fire
    void ClRing(float t) {
      const float burst = 1.38f; V2 c = clHome + new V2(222f, -4f); Vector3 tip = ClAt(t), mate = Ro(clHome + ClNow.Ally, 26f); float on = t < burst ? 1f : 0f; var f = new Vector3[4]; for (int i = 0; i < 4; i++) f[i] = ClBody(i, t);
      ClSwing(t, 0.11f, 0.22f, 12f); ClSwing(t, 0.52f, 0.68f, 12f); ClHead(t, 7f, Mathf.Max(RoL(t, 0f, 0.1f) * (1f - RoL(t, 1.5f, 1.9f)), 0f));
      float shut = RoS(t, 0.87f, 0.95f) * on, pull = RoS(t, 1.16f, burst);
      if (shut > 0f) { V2 m = V2.Zero; var ord = new[] { f[0], f[1], f[3], f[2] }; foreach (var v in ord) m += RoXY(v) * 0.25f; EfBegin(m); EfDown(); for (int i = 0; i < 4; i++) VTri(m, RoCore.WithAlpha((0.3f + 0.4f * pull) * shut), RoXY(ord[i]), RoMid.WithAlpha(0.36f * shut), RoXY(ord[(i + 1) % 4]), RoMid.WithAlpha(0.36f * shut)); Arc(c, 85f, 2.2f, RoHot.WithAlpha(0.8f * shut), 52); EfUp(); EfEnd(); }
      if (on > 0f) {
        float sz = 8.5f + 1.5f * pull, gone = 1f - RoL(t, 1.14f, 1.2f), loose = 1f - pull;
        if (t < 0.5f) ClShoot(tip, f[0], t, 0.2f, 0.27f, sz, 1f - RoL(t, 0.4f, 0.5f), -14f); ClShoot(f[0], f[1], t, 0.27f, 0.33f, sz, 1f, -10f * loose, 6f * loose);
        ClShoot(tip, mate, t, 0.64f, 0.72f, sz, gone, 12f); ClShoot(mate, f[2], t, 0.72f, 0.79f, sz, gone, 10f * loose, 6f); ClShoot(f[2], f[3], t, 0.79f, 0.85f, sz, 1f, 10f * loose, 5f * loose); ClShoot(f[3], f[1], t, 0.85f, 0.91f, sz, 1f, 10f * loose, 5f * loose); if (t > 0.9f) { ClShoot(f[2], f[0], t, 0.95f, 1.02f, sz, 1f, 8f * loose, 5f * loose); if (t > 1f) ClShoot(tip, f[0], t, 1f, 1.07f, sz, 1f, 0f, 7f * (1f - RoL(t, 1.12f, 1.2f)), 1.5f * pull); }
        float[] got = { 0.27f, 0.33f, 0.79f, 0.85f }; for (int i = 0; i < 4; i++) if (t > got[i]) ClWrap(f[i], 15f, 6f, t * 3f + i, 0.25f, RoL(t, got[i], got[i] + 0.06f));
        if (t > 0.95f && t < 1.2f) for (int i = 0; i < 4; i++) { var ord = new[] { f[0], f[1], f[3], f[2] }; ClPulse(ord[i], ord[(i + 1) % 4], MathX.Fmod((t - 0.95f) * 5f, 1f), 6f); }
      }
      float[] hits = { 0.27f, 0.33f, 0.79f, 0.85f, 0.91f }; int[] who = { 0, 1, 2, 3, 1 }; for (int i = 0; i < 5; i++) RoPop(ClBody(who[i], hits[i]), 24f, t - hits[i]); RoPop(mate, 18f, t - 0.72f);
      RoBurst(c, 85f, t - burst, 5, 130f); ClShatter(Ro(c, 26f), t - burst, 3, 16, 105f);
    }

    void ClLive(float t) {
      Vector3 tip = ClAt(t), mate = Ro(clHome + ClNow.Ally, 26f); var f = new Vector3[4]; for (int i = 0; i < 4; i++) f[i] = ClBody(i, t);
      var node = new[] { tip, f[0], f[1], mate, f[2], f[3] }; float[] join = { 0f, 0.22f, 0.6f, 0.95f, 1.3f, 1.65f }, pop = { 2.08f, 2.14f, 2.2f, 2.25f, 2.3f, 2.42f }; int n = 0; while (n < 5 && t > join[n + 1] - 0.07f) n++; float sz = 6.5f + 0.9f * n, buzz = 1.2f + 0.45f * n, hot = RoS(t, 1.86f, 2.05f);
      ClSwing(t, 0.11f, 0.21f, 12f); ClSwing(t, 2.0f, 2.1f, 15f); ClHead(t, 7f + 1.6f * n, RoL(t, 0.02f, 0.14f) * (1f - RoL(t, 2.35f, 2.7f)));
      for (int i = 1; i <= n; i++) {
        if (t > pop[i]) continue; Vector3 a = node[i - 1], b = node[i]; if (t > pop[i - 1]) { float u = RoL(t, pop[i - 1], pop[i]); Vector3 h = Vector3.Lerp(a, b, u); ClSpan(h, b, sz, 1f, 0f, buzz * 2f); EfPuff(RoXY(h), h.z, 24f, RoHot.WithAlpha(0.95f)); EfStick(Vector3.Lerp(a, b, Mathf.Max(0f, u - 0.5f)), h, 2f, 17f, RoMid.WithAlpha(0f), RoCore.WithAlpha(0.95f)); continue; }
        if (t < join[i]) ClShoot(a, b, t, join[i] - 0.07f, join[i], sz, 1f); else { ClSpan(a, b, sz + 2f * hot, 1f, i == 1 ? 10f * hot : 0f, buzz, 0f, -t * 60f); RoRay(a, b, 1.6f + 0.5f * n, 0.5f + 0.3f * Mathf.Sin(t * 50f + i), RoHot); }
        for (int j = 0; j < 2; j++) ClPulse(a, b, MathX.Fmod(t * 3.1f + j * 0.5f - i * 0.1f, 1f), 3.2f + 0.45f * n, t > join[i] ? 1f : 0f); ClFloorGlow(RoXY(a), RoXY(b), 24f + 3f * n, 0.34f);
      }
      for (int i = 1; i <= 5; i++) { RoPop(node[i], 22f, t - join[i]); if (i != 3) { if (t > join[i] && t < pop[i]) ClWrap(node[i], 15f, 5.5f, t * 5f + i, 0.3f, 1f); float g = t - pop[i]; if (g > 0f) { Vector3 at = ClBody(i == 1 ? 0 : i == 2 ? 1 : i - 2, pop[i]); RoBurst(RoXY(at), i == 5 ? 82f : 44f, g, i * 17, i == 5 ? 130f : 0f); ClShatter(at, g, i * 31, 5, 54f); } } }
    }

    void ClGlass(float t) {
      const float shot = 1.5f; V2 o = clHome + ClNow.Way(t); float half = ClHalf(t), R = ClReach(t), tight = RoS(t, 0.3f, 1.4f), on = RoL(t, 0.2f, 0.28f) * (1f - RoL(t, 1.4f, 1.48f)); Vector3 tip = ClAt(t), lens = tip + new Vector3(13f, 0f, 0f);
      ClHead(t, 6f + 4f * tight, RoL(t, 0f, 0.14f) * (1f - RoL(t, 1.6f, 2f)));
      if (on > 0f) {
        EfBegin(o); EfDown(); const int n = 18; for (int i = 0; i < n; i++) { float a0 = -half + 2f * half * i / n, a1 = -half + 2f * half * (i + 1) / n, e = Mathf.Abs((i + 0.5f) / n * 2f - 1f), al = on * (0.34f + 0.42f * tight) * (1f - 0.45f * e * e); V2 d0 = V2.FromAngle(a0), d1 = V2.FromAngle(a1); VQuad(o + d0 * 16f, RoCore.WithAlpha(al), o + d1 * 16f, RoCore.WithAlpha(al), o + d1 * R, RoMid.WithAlpha(al * 0.45f), o + d0 * R, RoMid.WithAlpha(al * 0.45f)); }
        for (int s = -1; s <= 1; s += 2) Line(o + V2.FromAngle(half * s) * 20f, o + V2.FromAngle(half * s) * R, 2.6f, RoHot.WithAlpha(0.9f * on)); Arc(o, R, 2.4f, RoHot.WithAlpha(0.9f * on), 20, -half, 2f * half); EfUp(); EfEnd();
        int rays = 9; for (int i = 0; i < rays; i++) { float an = half * (-0.9f + 1.8f * i / (rays - 1)), fl = 0.6f + 0.4f * Mathf.Sin(t * 23f + i * 2.1f); V2 d = V2.FromAngle(an); Vector3 far = Ro(o + d * R, 14f); EfStick(lens, far, 3f + 3f * tight, 9f * (1f - 0.5f * tight), RoCore.WithAlpha((0.4f + 0.45f * tight) * on * fl), RoMid.WithAlpha(0.08f * on)); }
        for (int i = 0; i < 24; i++) { float u = MathX.Fmod(RoH(i) + t * (1.3f + tight), 1f); V2 d = V2.FromAngle(half * (2f * RoH(i + 30) - 1f) * 0.95f); Vector3 p = Ro(o + d * (24f + (R - 24f) * u), 8f + 30f * RoH(i + 60)); EfStick(p - new Vector3(d.X, d.Y, 0f) * 14f, p, 0.5f, 2.6f, RoHot.WithAlpha(0f), RoCore.WithAlpha(on * Mathf.Sin(u * MathX.Pi))); }
      }
      float lensA = RoL(t, 0.14f, 0.24f) * (1f - RoL(t, 1.5f, 1.56f)); if (lensA > 0f) for (int k = 0; k < 3; k++) { Vector3 m = lens + new Vector3(k * 7f, 0f, 0f); float r = Mathf.Lerp(20f - 3f * k, 8f - k, tight); for (int i = 0; i < 20; i++) { float a = i * MathX.Tau / 20f + t * (2f - 3f * k), b = a + MathX.Tau / 20f; Func<float, Vector3> w = q => m + new Vector3(0.35f * Mathf.Sin(q), 0.94f * Mathf.Cos(q), Mathf.Sin(q)) * r; EfStick(w(a), w(b), 2.6f, 2.6f, RoHot.WithAlpha(lensA), RoCore.WithAlpha(lensA)); } }  // the burning glass: rings of light ahead of the rod
      for (int k = 1; k <= 2; k++) { Vector3 b = ClBody(k, t); float h = RoL(t, 0.7f, 1.4f) * (t < shot ? 1f : 0f); if (h > 0f) for (int i = 0; i < 7; i++) { float u = MathX.Fmod(RoH(i + k * 9) + t * 1.8f, 1f); V2 d = V2.FromAngle(RoH(i + k * 5 + 20) * MathX.Tau) * 11f; RoMote(b + new Vector3(d.X, d.Y, -14f + 44f * u), 2.4f, h * Mathf.Sin(u * MathX.Pi)); } }
      float g = t - shot; if (g < 0f) return; V2 far0 = clHome + new V2(430f, 0f), near0 = clHome + new V2(26f, 0f); float k1 = 1f - RoL(g, 0.05f, 0.34f), grow = RoL(g, 0f, 0.05f); Vector3 A = Ro(near0, 27f), B = Ro(V2.Lerp(near0, far0, grow), 24f);
      if (k1 > 0f) { RoRay(A, B, 20f * k1, k1, RoHot); ClFloorGlow(near0, RoXY(B), 60f, 0.7f * k1); ClChain(u => { Vector3 p = Vector3.Lerp(A, B, u); float an = u * 26f - t * 20f; return p + new Vector3(0f, Mathf.Cos(an), Mathf.Sin(an)) * (15f + 16f * (1f - k1)); }, (B - A).magnitude * 1.35f, 7f, k1); for (int i = 0; i < 4; i++) RoHoop(Ro(near0 + new V2(50f + 80f * i, 0f), 26f), 10f + 34f * RoOut(g, 0.02f * i, 0.3f), 0f, MathX.Pi / 2f - 0.2f, 3f * k1, RoCore.WithAlpha(k1), 22); }
      RoPop(A, 40f, g); for (int k = 1; k <= 2; k++) RoPop(ClBody(k, shot), 34f, g); float c1 = 1f - RoL(t, 1.78f, 1.95f); for (int s = 0; s < 2; s++) { int from = s == 0 ? 1 : 2, to = s == 0 ? 0 : 3; Vector3 a = ClBody(from, shot), b = ClBody(to, t); ClShoot(a, b, t, 1.51f, 1.58f, 8.5f, c1, s == 0 ? 12f : -12f, 0f, 2f); RoPop(ClBody(to, 1.58f), 28f, t - 1.58f); }
    }

    // ---- Alt
    void ClShackle(float t) {
      const float down = 0.42f, rip = 1.52f; V2 o = clHome + new V2(22f, 2f); Vector3 foot = Ro(o, 4f); float g = t - down, on = t < rip ? 1f : 0f, R = 175f;
      ClHead(t, 8f, RoL(t, 0.05f, 0.2f) * (1f - RoL(t, 1.8f, 2.2f))); ClSwing(t, 0.34f, 0.42f, 18f); ClSwing(t, 1.5f, 1.58f, 18f);
      if (t > 0.12f && t < down) { EfBegin(clHome); EfDown(); Circle(clHome, R, RoMid.WithAlpha(0.1f), 52); Arc(clHome, R, 2.2f, RoHot.WithAlpha(0.8f), 64); EfUp(); EfEnd(); }
      if (g > 0f) {
        float fade = 1f - RoL(t, rip, rip + 0.4f); EfBegin(clHome); EfDown(); FanGradient(clHome, R, RoMid.WithAlpha(0.34f * fade), RoMid.WithAlpha(0.06f * fade), 48); Arc(clHome, R * RoOut(g, 0f, 0.2f), 2.6f, RoHot.WithAlpha(0.9f * fade), 64); for (int i = 0; i < 11; i++) { float an = (i + 0.5f * RoH(i)) * MathX.Tau / 11f; V2 q = o; for (int j = 1; j <= 3; j++) { V2 p = o + V2.FromAngle(an + 0.3f * (RoH(i * 3 + j) - 0.5f)) * (20f * j * RoOut(g, 0f, 0.1f)); Line(q, p, 4f - j, RoCore.WithAlpha(0.95f * fade)); q = p; } } EfUp(); EfEnd();  // the floor cracked with light
        if (g < 0.5f) { EfWave(clHome, R * RoOut(g, 0f, 0.3f), 40f * (1f - g / 0.5f), RoHot.WithAlpha(0.9f * (1f - g / 0.5f)), 54); RoShaft(o, 44f * (1f - g / 0.5f), 150f, RoHot.WithAlpha(0.8f * (1f - g / 0.5f))); } RoPop(foot, 46f, g);
        for (int k = 0; k < 5; k++) { V2 s = ClNow.Foes[k]; float at = 0.44f + s.Length / 1100f; Vector3 b = ClBody(k, t, 6f); if (on > 0f) {
            Vector3 f0 = foot; float sn = k % 2 == 0 ? 1f : -1f, tense = RoS(t, at, at + 0.15f); float kk = RoL(t, down, at); Vector3 e = Vector3.Lerp(f0, b, kk); Vector3 d = e - f0, side = new Vector3(-d.y, d.x, 0f).normalized; ClChain(u => { Vector3 p = f0 + d * u + side * (sn * 13f * (1f - tense) * Mathf.Sin(u * 9f) + 0.9f * tense * Mathf.Sin(u * 20f + t * 60f)); p.z = 3.5f + 5f * tense * Mathf.Sin(u * MathX.Pi); return p; }, d.magnitude * 1.03f, 9f, 1f); ClFloorGlow(o, RoXY(e), 22f, 0.4f);
            for (int j = 0; j < 2; j++) { float up = RoL(t, at + 0.05f * j, at + 0.05f * j + 0.1f); if (up > 0f) ClWrap(b + new Vector3(0f, 0f, 8f + 16f * j), 16f, 6f, k + j * 2f, j == 0 ? -0.22f : 0.26f, 1f, up); } }
          RoPop(ClBody(k, at), 26f, t - at); float q2 = t - rip; if (q2 > 0f) { Vector3 w = ClBody(k, rip); ClShatter(w, q2, k * 23, 8, 62f); RoBurst(RoXY(w), 46f, q2, k * 19); Vector3 e2 = Vector3.Lerp(foot, w, RoL(q2, 0f, 0.14f)); if (q2 < 0.18f) { float u = 1f - q2 / 0.18f; RoRay(foot, w, 6f * u, u, RoHot); ClFloorGlow(o, RoXY(w), 30f * u, 0.8f * u); } } }
      }
    }

    /// The rod on its own: `b` the way its head points.
    void ClLooseRod(Vector3 head, Vector3 way, float a = 1f) { Vector3 w = way.normalized * 34f, butt = head - w; butt.z = Mathf.Max(1f, butt.z); EfStick(butt, head - w * 0.2f, 4.4f, 3.6f, new Rgba(0.28f, 0.2f, 0.4f, a), new Rgba(0.62f, 0.62f, 0.7f, a)); EfStick(butt, butt + w * 0.08f, 6f, 6f, new Rgba(0.9f, 0.7f, 0.28f, a), new Rgba(0.9f, 0.7f, 0.28f, a)); Vector3 s = Vector3.Cross(way.normalized, ClNrm).normalized * 7f; for (int i = -1; i <= 1; i++) { EfStick(head - w * 0.2f, head + s * i, 2.4f, 2f, new Rgba(0.75f, 0.75f, 0.8f, a), new Rgba(0.95f, 0.78f, 0.35f, a)); EfPuff(RoXY(head + s * i), (head + s * i).z, 4.5f, RoCore.WithAlpha(a)); } }
    void ClTrip(float t) {
      const float thrown = 0.23f, stuck = 0.4f, back = 1.38f, caught = 1.6f; V2 pin = clHome + ClPin; Vector3 P = Ro(pin, 30f), hand = ClAt(t, 0f); ClHead(t, 7f, (ClNoRod ? 0f : 1f) * RoL(t, 0f, 0.1f) * (1f - RoL(t, 1.8f, 2.2f))); ClSwing(t, 1.6f, 1.68f, 14f);
      if (t >= thrown && t < caught) {
        Vector3 from = ClAt(thrown); Vector3 head = t < stuck ? Vector3.Lerp(from, P, RoL(t, thrown, stuck)) + new Vector3(0f, 0f, 14f * Mathf.Sin(MathX.Pi * RoL(t, thrown, stuck))) : t < back ? P : Vector3.Lerp(P, ClAt(caught), RoS(t, back, caught));
        bool planted = t >= stuck && t < back; Vector3 d = planted ? new Vector3(0.16f, 0f, -1f) : t < stuck ? P - from + new Vector3(0f, 0f, 30f * Mathf.Cos(MathX.Pi * RoL(t, thrown, stuck))) : hand - P; if (planted) ClLooseRod(new Vector3(P.x, P.y, 42f), new Vector3(-0.1f, 0f, 1f)); else ClLooseRod(head, d);
        Vector3 end = planted ? new Vector3(P.x, P.y, 30f) : head; float taut = RoS(t, 0.44f, 0.56f); ClSpan(hand, end, 9f, 1f, 16f * (1f - taut), 1.3f, 0f, t < stuck ? t * 300f : t > back ? -t * 400f : 0f); ClFloorGlow(RoXY(hand), RoXY(end), 30f, 0.5f); for (int j = 0; j < 3; j++) if (planted) ClPulse(hand, end, MathX.Fmod(t * 2.4f + j / 3f, 1f), 5f);
        if (!planted) { EfStick(head - d.normalized * 60f, head, 1f, 15f, RoMid.WithAlpha(0f), RoHot.WithAlpha(0.9f)); EfPuff(RoXY(head), head.z, 15f, RoHot.WithAlpha(0.85f)); }
        float sw = RoL(t, 0.5f, 0.6f) * (1f - RoL(t, 1.2f, 1.5f)); if (sw > 0f) { EfBegin((clHome + pin) * 0.5f); EfDown(); const int n = 10; float t0 = Mathf.Max(0.5f, t - 0.32f), t1 = Mathf.Min(t, 1.12f); for (int i = 0; i < n && t1 > t0; i++) { float u0 = i / (float)n, u1 = (i + 1f) / n; V2 a = clHome + ClWalk(Mathf.Lerp(t0, t1, u0)), b = clHome + ClWalk(Mathf.Lerp(t0, t1, u1)); VTri(pin, RoMid.WithAlpha(0.1f * sw), a, RoHot.WithAlpha(0.55f * u0 * sw), b, RoHot.WithAlpha(0.55f * u1 * sw)); } EfUp(); EfEnd(); }  // where the line has just been
      }
      RoBurst(pin, 42f, t - stuck, 9, 90f); for (int k = 0; k < 3; k++) { float h = ClCross(ClNow.Foes[k]); RoPop(ClBody(k, h, 14f), 30f, t - h); } RoPop(ClAt(1.6f), 30f, t - 1.6f); RoPop(Ro(clHome + ClNow.Ally, 20f), 18f, t - 0.72f);
    }

    static readonly V2[] ClShotsFrom = { new V2(1f, -0.1f), new V2(0.8f, 0.6f), new V2(0.2f, -1f), new V2(-0.9f, -0.5f), new V2(-1f, 0.3f), new V2(0.1f, 1f), new V2(0.7f, -0.75f), new V2(-0.6f, 0.85f) };
    void ClWheel(float t) {
      const float crack = 1.34f, R = 118f; V2 o = clHome; float on = RoL(t, 0.2f, 0.36f) * (1f - RoL(t, 1.14f, 1.24f)); ClHead(t, 7f, RoL(t, 0.05f, 0.15f) * (1f - RoL(t, 1.6f, 2f)));
      if (on > 0f) {
        EfBegin(o); EfDown(); FanGradient(o, R, RoMid.WithAlpha(0.1f * on), RoHot.WithAlpha(0.4f * on), 48); Arc(o, R * on, 3f, RoCore.WithAlpha(0.95f * on), 60); EfUp(); EfEnd();
        Func<float, float, Vector3> way = (q, u) => { Vector3 h = ClAt(Mathf.Max(0.16f, q - 0.065f * u)); V2 d = RoXY(h) - o; float r0 = d.Length; d = d.Normalized(); return Ro(o + d * Mathf.Lerp(r0, R, u * on), Mathf.Lerp(h.z, 22f, u)); };
        for (int k = 7; k >= 1; k--) { float q = t - k * 0.011f, al = on * 0.34f * (1f - k / 8f); if (q < 0.2f) continue; Vector3 a = way(q, 0.1f); for (int i = 1; i <= 7; i++) { Vector3 b = way(q, 0.1f + 0.9f * i / 7f); EfStick(a, b, 11f, 11f, RoMid.WithAlpha(al), RoHot.WithAlpha(al)); a = b; } }
        ClChain(u => way(t, u), R * 0.95f, 9.5f, on); Vector3 e = way(t, 1f); RoSun(e, 6f, t, on, false); RoTrail(q => way(q, 1f), t, 0.25f, 0.13f, 13f); EfWave(o, R, 20f, RoHot.WithAlpha(0.4f * on), 52);
      }
      for (int i = 0; i < 8; i++) { V2 d = ClShotsFrom[i].Normalized(); float hit = 0.34f + 0.1f * i, age = t - hit, far = R + 260f * -age; if (age < 0f && far < 300f) { Vector3 p = Ro(o + d * far, 22f); EfPuff(RoXY(p), p.z, 9f, new Rgba(1f, 0.2f, 0.16f, 0.6f)); RoDisc(p, 5f, new Rgba(1f, 0.9f, 0.85f), new Rgba(1f, 0.35f, 0.25f), new Rgba(0.9f, 0.1f, 0.1f)); } RoPop(Ro(o + d * R, 22f), 20f, age); }  // their shots, broken on it
      if (t > 1.16f && t < crack) { Vector3 h = ClAt(t); float k = RoL(t, 1.16f, crack); ClChain(u => { Vector3 b = ClAt(Mathf.Max(1.12f, t - 0.07f * u)); return Vector3.Lerp(h, b + new Vector3(-20f + 90f * k, 0f, 40f * (1f - k)), u); }, 100f, 9f, 1f); }
      float g = t - crack; RoBurst(o + new V2(40f, 0f), 150f, g, 41, 130f); ClShatter(Ro(o + new V2(44f, 0f), 12f), g, 7, 14, 120f); if (g > 0f && g < 0.45f) EfWave(o + new V2(40f, 0f), 150f * RoOut(g, 0f, 0.35f), 44f * (1f - g / 0.45f), RoCore.WithAlpha(0.9f * (1f - g / 0.45f)), 54);
    }

    /// An anchor of light, its crown at `c`, leaning `lean`.
    void ClAnchor(Vector3 c, float s, float lean, float a) {
      if (a <= 0.01f) return; Vector3 up = new Vector3(Mathf.Sin(lean), 0f, Mathf.Cos(lean)), side = new Vector3(Mathf.Cos(lean), 0.25f, -Mathf.Sin(lean)).normalized; Func<float, float, Vector3> at = (x, y) => c + side * (x * s) + up * (y * s);
      Action<Vector3, Vector3, float> bar = (p, q, w) => { p.z = Mathf.Max(1f, p.z); q.z = Mathf.Max(1f, q.z); EfStick(p, q, w * 1.9f, w * 1.9f, RoMid.WithAlpha(0.3f * a), RoMid.WithAlpha(0.3f * a)); EfStick(p, q, w, w, RoHot.WithAlpha(a), RoHot.WithAlpha(a)); EfStick(p, q, w * 0.45f, w * 0.45f, RoCore.WithAlpha(a), RoCore.WithAlpha(a)); };
      bar(at(0f, 0f), at(0f, 1.6f), 0.2f * s); bar(at(-0.5f, 1.3f), at(0.5f, 1.3f), 0.15f * s); for (int i = 0; i < 12; i++) { float q = i * MathX.Tau / 12f, r = (i + 1) * MathX.Tau / 12f; bar(at(0.2f * Mathf.Cos(q), 1.8f + 0.2f * Mathf.Sin(q)), at(0.2f * Mathf.Cos(r), 1.8f + 0.2f * Mathf.Sin(r)), 0.09f * s); }
      for (int k = -1; k <= 1; k += 2) { Vector3 q = at(0f, 0f); for (int i = 1; i <= 6; i++) { float an = i / 6f * 1.25f; Vector3 p = at(k * 0.95f * Mathf.Sin(an), 0.95f * (1f - Mathf.Cos(an))); bar(q, p, (0.22f - 0.012f * i) * s); q = p; } bar(q, at(k * 0.62f, 0.72f), 0.13f * s); bar(q, at(k * 1.18f, 0.86f), 0.13f * s); bar(q, at(k * 0.94f, 1.02f), 0.16f * s); }
    }
    void ClDropAnchor(float t) {
      const float land = 0.72f, drag = 1.3f, end = 1.62f; V2 c = clHome + ClAnchorAt(t), c0 = clHome + ClDrop; Vector3 tip = ClAt(t); float fade = 1f - RoL(t, 1.72f, 2.05f), s = 36f; ClHead(t, 8f, RoL(t, 0.04f, 0.16f) * (1f - RoL(t, 1.8f, 2.2f))); ClSwing(t, 0.58f, 0.72f, 15f);
      float fall = RoL(t, 0.5f, land); fall *= fall; Vector3 crown = Ro(c, Mathf.Lerp(330f, 2f, fall)); float lean = t < land ? 0.08f * Mathf.Sin(t * 20f) : 0.22f + 0.5f * RoS(t, 1.16f, 1.34f);
      if (t < land && t > 0.1f) { float k = RoL(t, 0.1f, 0.4f); EfBegin(c0); EfDown(); Circle(c0, 92f, RoMid.WithAlpha(0.16f * k), 44); Arc(c0, 92f, 2.4f, RoHot.WithAlpha(0.9f * k), 56); Arc(c0, 92f * (1f - RoL(t, 0.3f, land)), 2.4f, RoCore.WithAlpha(k), 44); EfUp(); EfEnd(); RoShaft(c0, 60f * k, 300f, RoHot.WithAlpha(0.3f * k)); }
      if (t > 0.18f && t < land) { float k = RoOut(t, 0.18f, 0.4f); Vector3 sky = Vector3.Lerp(tip, Ro(clHome + new V2(120f, -10f), 380f), k); ClChain(u => { Vector3 p = Vector3.Lerp(tip, sky, u); p.x += 8f * Mathf.Sin(u * 7f - t * 16f) * u * (1f - fall); return p; }, (sky - tip).magnitude, 10f, 1f, -t * 200f); for (int j = 0; j < 3; j++) ClPulse(tip, sky, MathX.Fmod(t * 3f + j / 3f, 1f), 7f); }
      if (t > 0.46f && fade > 0f) {
        Vector3 ring = crown + new Vector3(Mathf.Sin(lean), 0f, Mathf.Cos(lean)) * (s * 2f); if (t < land) EfStick(ring + new Vector3(0f, 0f, 150f), crown, 4f, 40f, RoMid.WithAlpha(0f), RoHot.WithAlpha(0.55f)); ClAnchor(crown, s, lean, fade); RoGlow(c, 70f, 0.6f * fade * (t < land ? 0.3f : 1f));
        if (t > land) { float taut = RoS(t, 1.14f, 1.3f); ClSpan(tip, ring, 10f, fade * RoL(t, land, land + 0.05f), 30f * (1f - taut), 1.6f * taut * (t < end ? 1f : 0f)); } else ClSpan(ring, ring + new Vector3(0f, 0f, 260f), 10f, 1f);
      }
      if (t > drag) { float a = 1f - RoL(t, 1.8f, 2.3f); EfBegin((c + c0) * 0.5f); EfDown(); for (int k = -1; k <= 1; k++) { V2 y = new V2(0f, k * 26f); for (int j = 0; j < 8; j++) { V2 u = V2.Lerp(c0, c, j / 8f) + y, w = V2.Lerp(c0, c, (j + 1) / 8f) + y; float q = (j + 1) / 8f; Line(u, w, (8f - 3f * Mathf.Abs(k)) * (0.4f + 0.6f * q), RoDeep.WithAlpha(0.7f * a * q)); Line(u, w, 3f * (0.4f + 0.6f * q), RoCore.WithAlpha(0.95f * a * q)); } } EfUp(); EfEnd(); ClFloorGlow(c0, c, 56f, 0.45f * a);  // the furrow it ploughs
        if (t < end) for (int i = 0; i < 18; i++) { float u = MathX.Fmod(RoH(i) + t * 3.2f, 1f); V2 p = c + new V2(20f * u - 6f, (RoH(i + 9) - 0.5f) * 84f * (0.5f + u)); RoMote(Ro(p, 3f + 50f * u * (1.3f - u)), 3.2f * (1f - u * 0.5f), 1f - u); } }
      RoBurst(c0, 92f, t - land, 21, 200f); ClShatter(Ro(c0, 10f), t - land, 11, 8, 90f); RoPop(Ro(c, 22f), 50f, t - end); RoBurst(clHome + ClAnchorAt(end), 64f, t - end, 51);
    }

    void DrawChainMock(float t0) {
      var m = ClNow; if (m == null || m.Body == null) return; float t = clT; switch (clLook) { case "ring": ClRing(t); break; case "live": ClLive(t); break; case "glass": ClGlass(t); break; case "shackle": ClShackle(t); break; case "trip": ClTrip(t); break; case "wheel": ClWheel(t); break; case "anchor": ClDropAnchor(t); break; }
      int n = 0; foreach (float h in m.Heals) RoHealed(clHome + m.Ally, t - h, 13 * n++);
    }
  }
}
static partial class Shot {
  static bool ChainClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CHAINMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.ChainLight); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp;
    ArenaApp.clLook = look; ArenaApp.clHome = home; var m = ArenaApp.ClNow; var foes = new List<Enemy>(); bool today = m.Body == null;
    foreach (var s in m.Foes) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("ORBZOOM") ?? m.Zoom.ToString(inv), inv);
    var stops = m.Stops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = m.End; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var casts = look == "today" ? new[] { 0.1f, 0.6f, 1.1f } : new[] { 0.8f, 1.3f, 1.8f }; var fxs = new List<KeyValuePair<float, Effect>>(); var light = Defs.BulletColor(Defs.HolyShot);  // the game's own effects, as Core sends them
    if (today) {
      if (look == "today-alt") { V2 rod = home + new V2(228f, -6f); fxs.Add(new KeyValuePair<float, Effect>(0.25f, new Effect { Kind = FxKind.ChainRod, Pos = rod, Pos2 = home, Color = Game.ChainRodLight, Radius = Game.ChainRodReach, Dur = Game.ChainRodTime })); foreach (float c in casts) foreach (var s in m.Foes) fxs.Add(new KeyValuePair<float, Effect>(c, new Effect { Kind = FxKind.Bolt, Pos = Game.ChainRodTipOf(rod), Pos2 = home + s, Color = light, Dur = 0.2f })); }
      foreach (float c in casts) { fxs.Add(new KeyValuePair<float, Effect>(c, new Effect { Kind = FxKind.LightCone, Pos = home, Pos2 = home + new V2(320f, 0f), Color = light, Radius = 0.61f, Dur = 0.3f })); foreach (var s in m.Foes) fxs.Add(new KeyValuePair<float, Effect>(c, new Effect { Kind = FxKind.Bolt, Pos = home + new V2(me.Def.BodyR, 0f), Pos2 = home + s, Color = light, Dur = 0.2f })); }
    }
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); ArenaApp.clT = t; g.State = MatchState.Fighting; g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home + m.Way(t); me.Aim = m.Aim(t); me.AimAt = me.Pos + V2.FromAngle(me.Aim) * 220f;
      if (i > 0) foreach (var fx in fxs) { fx.Value.T = t - fx.Key; if (fx.Value.T >= 0f && fx.Value.T < fx.Value.Dur) g.Effects.Add(fx.Value); }
      ally.Pos = ally.Disp = home + m.Ally; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f; ally.Hp = ally.MaxHp * (0.35f + 0.2f * m.Heals.Count(h => t > h));
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.ClFoe(k, t, out fl, out st); if (today) fl = i > 0 && casts.Any(c => t >= c && t < c + 0.1f);
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      for (int k = 0; i > 0 && k < m.Shakes.Length; k += 2) if (was < m.Shakes[k] && t >= m.Shakes[k]) rattle.Invoke(app, new object[] { m.Shakes[k + 1], 0.22f });  // (ClipFeel.cs's own shake, at the game's numbers)
      was = t; Time.time += dt; Time.unscaledTime += 1f / 60f; Time.deltaTime = dt; Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", Environment.GetEnvironmentVariable("ORBBODY") == "1" ? me.Pos + new V2(6f, -10f) : home + m.Look); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f); set("fxShake", 1);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("ORBLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
