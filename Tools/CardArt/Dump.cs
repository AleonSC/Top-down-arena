using System; using System.IO; using System.Text; using System.Reflection; using Arena;
static class Dump {
  static string J(string s){ return "\"" + (s??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n"," ") + "\""; }
  static void Main(string[] a){
    var ik = typeof(PixelArt).GetMethod("IconKey", BindingFlags.NonPublic|BindingFlags.Static);
    var by = (System.Collections.IDictionary)typeof(PixelArt).GetField("ByUpgrade", BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
    var o = new StringBuilder("[\n"); int n=0;
    foreach (var u in Upgrades.All) {
      string key = (string)ik.Invoke(null,new object[]{u});
      var rows = PixelArt.RowsFor(u);
      if (n++>0) o.Append(",\n");
      o.Append("{\"i\":"+(n-1)+",\"name\":"+J(u.Name)+",\"desc\":"+J(u.Desc)+",\"rarity\":"+J(u.Rarity.ToString())+",\"tag\":"+J(Upgrades.TagOf(u))+",\"kind\":"+J(u.Kind.ToString())+",\"grants\":"+J(u.Grants.ToString())+",\"kit\":"+J(u.Kit.HasValue?u.Kit.Value.ToString():"")+",\"role\":"+J(u.Role.HasValue?u.Role.Value.ToString():"")+",\"req\":"+J(u.RequiresAbility.ToString())+",\"boss\":"+J(u.Boss.HasValue?u.Boss.Value.ToString():"")+",\"unoffered\":"+(u.Unoffered?"true":"false")+",\"calling\":"+J(u.Calling.ToString())+",\"by\":"+(by.Contains(u.Name)?"true":"false")+",\"key\":"+J(key)+",\"rows\":["+(rows==null?"":string.Join(",",Array.ConvertAll(rows,J)))+"]}");
    }
    File.WriteAllText(a[0], o.Append("\n]").ToString());
    Console.WriteLine(n);
  }
}
