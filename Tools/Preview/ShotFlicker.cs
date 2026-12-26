using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// FLICKER=<n>/<of>[,<weapon>...] (GPU=1 VIEW=3d; flicker.sh runs it): every weapon held by its own class and role in the 3D view (or only those named), one at a
// time, close up, the n-th share of them: standing, running, and with Fire held, a few frames in a row of each as they go to the graphics card
// (<name>-<weapon>-<pose>-<frame>.gpu), for zfight.py to look for surfaces that fight over the same place.
static partial class Shot {
  static bool FlickerClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FLICKER"); if (env == null) return false;
    var parts = env.Split(','); int share = int.Parse(parts[0].Split('/')[0]), of = int.Parse(parts[0].Split('/')[1]);
    int row = int.Parse(Environment.GetEnvironmentVariable("FLICKERROW") ?? "3"); float zoom = float.Parse(Environment.GetEnvironmentVariable("FLICKERZOOM") ?? "6", System.Globalization.CultureInfo.InvariantCulture);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    var me = g.Players[host.MyId]; var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v));
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; }  // (the wave goes on)
    var ids = Enum.GetValues(typeof(WeaponId)).Cast<WeaponId>().Where(w => w != WeaponId.TrainingPistol && (parts.Length < 2 || parts.Skip(1).Contains(w.ToString()))).Where((w, i) => i % of == share).ToList();
    Input.mousePosition = new Vector3(640f, 360f, 0f); V2 home = new V2(700f, 450f);
    foreach (var id in ids) {
      var w = Defs.WeaponOf(id); if (w == null) continue;
      me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Combo = 0; me.FireCd = 0f;
      int n = 0;
      foreach (var pose in new[] { "stand", "run", "fire" }) {
        int warm = pose == "stand" ? 30 : pose == "run" ? 22 : 16; float aim = pose == "run" ? 0.9f : pose == "fire" ? 0.4f : 1.2f; me.Pos = me.Disp = home; me.Aim = aim;
        for (int i = 0; i < warm + row; i++) {
          g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; g.Bullets.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
          HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(aim) * 220f, Fire = pose == "fire", Move = pose == "run" ? V2.FromAngle(aim) : V2.Zero };
          Step(host); me.Disp = me.Pos; me.Flash = 0f;
          Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
          set("camZoom", zoom); set("camFocus", me.Disp + new V2(8f, -12f)); set("trauma", 0f);
          if (i >= warm) GpuRecord(name + "-" + id + "-" + pose + "-" + (i - warm), true, frame);
          else if (i >= warm - 12) { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
          GL.Tris.Clear(); GUI.Log.Clear(); n++;
        }
      }
    }
    Environment.Exit(0); return true;
  }
}
