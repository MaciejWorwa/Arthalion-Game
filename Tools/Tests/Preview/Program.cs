// Zrzut wygenerowanej lokacji do JSON (podgląd grafiki bez Unity): dotnet run -- <lokacja> <minuta_dnia> <wyjście.json> [głębokość]
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Arthalion;
class Program {
  static string Q(string s) => s == null ? "null" : "\"" + s.Replace("\\","\\\\").Replace("\"","\\\"") + "\"";
  static int Main(string[] args) {
    string dir = null;
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) {
      var cand = Path.Combine(d.FullName, "Assets", "Resources", "Arthalion", "Data");
      if (Directory.Exists(cand)) { dir = cand; break; }
    }
    var db = new GameDB();
    db.Load(Directory.GetFiles(dir, "*.json").OrderBy(f => f).Select(f => new KeyValuePair<string,string>(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f))));
    string loc = args.Length > 0 ? args[0] : "przylesie";
    int minute = args.Length > 1 ? int.Parse(args[1]) : 720;
    string outp = args.Length > 2 ? args[2] : "level.json";
    int depth = args.Length > 3 ? int.Parse(args[3]) : 0;
    var game = new Game(db);
    game.NewGame(new Game.NewGameOptions { name = "Podgląd", race = "human", profession = "mercenary", homeland = "ligort", seed = int.TryParse(Environment.GetEnvironmentVariable("PREVIEW_SEED"), out var pvSeed) ? pvSeed : 99 });
    game.state.time.minute = minute;
    game.EnterLocation(loc, "edge");
    if (depth > 0) game.ChangeDepth(depth, "stairs_up");
    if (args.Length > 5) { game.player.x = int.Parse(args[4]); game.player.y = int.Parse(args[5]); game.UpdateVisibility(); }
    var lv = game.level; var m = lv.map;
    // światło – ta sama matematyka co WorldView.UpdateLighting (bez migotania)
    var fog = new float[m.w * m.h * 4];
    {
      float day = lv.dark ? 0f : Calendar.Daylight(game.state.time);
      float moon = Calendar.FullMoon(game.state.time) ? 0.36f : 0.22f;
      float ambient = lv.dark ? 0.05f : Math.Max(moon, day);
      float lightRad = game.stats.Mod("light"); if (lightRad <= 0) lightRad = 2.5f;
      float dusk = lv.dark ? 0f : Math.Clamp(1f - Math.Abs(day * 2f - 1f), 0, 1) * (day > 0.02f && day < 0.98f ? 1f : 0f);
      float[] nightCol = lv.dark ? new[]{0.02f,0.02f,0.035f} : new[]{0.03f,0.05f,0.14f};
      float[] duskCol = {0.32f,0.12f,0.16f};
      float[] darkCol = new float[3]; for (int k=0;k<3;k++) darkCol[k] = nightCol[k] + (duskCol[k]-nightCol[k])*dusk*0.6f;
      var acc = new float[m.w*m.h]; var R = new float[m.w*m.h]; var G = new float[m.w*m.h]; var B = new float[m.w*m.h];
      var tmp = new bool[m.w*m.h];
      foreach (var l in lv.Lights()) {
        int r = (int)Math.Ceiling(l.radius); Fov.Compute(lv, l.x, l.y, r, tmp);
        var c = l.color; float cr = Convert.ToInt32(c.Substring(1,2),16)/255f, cg = Convert.ToInt32(c.Substring(3,2),16)/255f, cb = Convert.ToInt32(c.Substring(5,2),16)/255f;
        for (int y = Math.Max(0,l.y-r); y <= Math.Min(m.h-1,l.y+r); y++) for (int x = Math.Max(0,l.x-r); x <= Math.Min(m.w-1,l.x+r); x++) {
          int i = m.I(x,y); if (!tmp[i]) continue; float d = (float)Math.Sqrt((x-l.x)*(x-l.x)+(y-l.y)*(y-l.y)); float k = Math.Clamp(1f-d/l.radius,0,1); if (k<=0) continue; k = k*k*(3-2*k)*l.intensity*0.92f;
          acc[i]+=k; R[i]+=k*cr; G[i]+=k*cg; B[i]+=k*cb; }
      }
      for (int y=0;y<m.h;y++) for (int x=0;x<m.w;x++) { int i=m.I(x,y); if (!m.visible[i]) continue; float d=(float)Math.Sqrt((x-game.player.x)*(x-game.player.x)+(y-game.player.y)*(y-game.player.y)); float v=Math.Clamp(1.15f-d/Math.Max(1f,lightRad),0,1)*0.95f; if(v<=0) continue; float warm = lv.dark||day<0.5f?0.55f:0.2f; acc[i]+=v; R[i]+=v*warm; G[i]+=v*0.72f*warm; B[i]+=v*0.42f*warm; }
      for (int i=0;i<m.w*m.h;i++) {
        float A, r_, g_, b_;
        if (!m.explored[i]) { A=1; r_=g_=b_=0; }
        else if (!m.visible[i]) { A=(lv.dark?205:175)/255f; r_=6/255f; g_=8/255f; b_=16/255f; }
        else {
          float la = Math.Min(1.4f, acc[i]); float bright = 1f-(1f-ambient)*(1f-Math.Min(1f,la)); float darkA=(1f-bright)*(lv.dark?0.93f:0.86f);
          float glowA = Math.Min(1f,la)*0.24f*(1f-ambient*0.85f); float gr = la>0.001f?R[i]/acc[i]:0, gg = la>0.001f?G[i]/acc[i]:0, gb = la>0.001f?B[i]/acc[i]:0;
          A = darkA + glowA*(1-darkA);
          if (A <= 0.003f) { A=0; r_=g_=b_=0; } else { r_=(darkCol[0]*darkA+gr*glowA*(1-darkA))/A; g_=(darkCol[1]*darkA+gg*glowA*(1-darkA))/A; b_=(darkCol[2]*darkA+gb*glowA*(1-darkA))/A; }
        }
        fog[i*4]=r_; fog[i*4+1]=g_; fog[i*4+2]=b_; fog[i*4+3]=A;
      }
    }
    var sb = new StringBuilder();
    sb.Append("{\"w\":" + m.w + ",\"h\":" + m.h + ",\"dark\":" + (lv.dark ? "true" : "false"));
    sb.Append(",\"daylight\":" + Calendar.Daylight(game.state.time).ToString(System.Globalization.CultureInfo.InvariantCulture));
    sb.Append(",\"season\":" + Q(Calendar.SeasonGodId(game.state.time)));
    sb.Append(",\"player\":[" + game.player.x + "," + game.player.y + "]");
    sb.Append(",\"ground\":[");
    for (int i = 0; i < m.w * m.h; i++) { var g = m.G(i % m.w, i / m.w); if (i > 0) sb.Append(','); sb.Append(Q(g.sprite ?? g.id)); }
    sb.Append("],\"variant\":[" + string.Join(",", m.variant.Select(v => v.ToString())) + "]");
    sb.Append(",\"feature\":[");
    for (int i = 0; i < m.w * m.h; i++) { if (i > 0) sb.Append(','); if (m.feature[i] == 0) sb.Append("null"); else { var f = m.F(i % m.w, i / m.w); sb.Append(Q(f.sprite ?? f.id)); } }
    sb.Append("],\"objects\":[");
    bool first = true;
    foreach (var o in lv.objects) { if (!first) sb.Append(','); first = false;
      sb.Append("{\"kind\":" + Q(o.kind) + ",\"sprite\":" + Q(o.sprite) + ",\"x\":" + o.x + ",\"y\":" + o.y + ",\"open\":" + (o.open?"true":"false") + ",\"used\":" + (o.used?"true":"false") + "}"); }
    sb.Append("],\"actors\":[");
    first = true;
    foreach (var a in lv.actors) { if (a.dead) continue; if (!first) sb.Append(','); first = false;
      string spr = a == game.player ? "pc_human_mercenary_m" : a.Sprite;
      float sc = a is MonsterActor ma ? ma.def.scale : 1f;
      // postacie składane z warstw – opis wyglądu dla render.py (actors.compose_look)
      Look lk = a == game.player ? Looks.ForPlayer(game.state.pc) : a is NpcActor na ? Looks.ForNpc(na.npcId, na.name, na.race, na.role, na.gender, db.races.TryGetValue(na.race ?? "human", out var nrd) ? nrd : null) : null;
      string look = lk == null ? "null" : "{\"race\":" + Q(lk.race) + ",\"body\":" + Q(lk.body) + ",\"skin\":" + lk.skin + ",\"hair\":" + lk.hair + ",\"style\":" + Q(lk.hairStyle) + ",\"beard\":" + Q(lk.beard) + ",\"eyes\":" + Q(lk.eyes) + ",\"mark\":" + Q(lk.mark) + ",\"hide\":" + (lk.hideHair ? "true" : "false") + "}";
      sb.Append("{\"sprite\":" + Q(spr) + ",\"look\":" + look + ",\"x\":" + a.x + ",\"y\":" + a.y + ",\"flip\":" + (a.flipX?"true":"false") + ",\"scale\":" + sc.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}"); }
    sb.Append("],\"roofs\":[");
    first = true;
    foreach (var r in lv.roofs) { if (!first) sb.Append(','); first = false;
      var px = RoofPainter.Paint(r, out int pw, out int ph, out int chx, out int chy);
      sb.Append("{\"x\":" + r.x + ",\"y\":" + r.y + ",\"w\":" + r.w + ",\"h\":" + r.h + ",\"pw\":" + pw + ",\"ph\":" + ph + ",\"mat\":" + Q(r.mat) + ",\"facade\":" + Q(r.facade) + ",\"px\":\"" + Convert.ToBase64String(px) + "\"}"); }
    sb.Append("],\"labels\":[");
    first = true;
    foreach (var l in lv.labels) { if (!first) sb.Append(','); first = false; sb.Append("{\"text\":" + Q(l.text) + ",\"kind\":" + Q(l.kind) + ",\"x\":" + l.x + ",\"y\":" + l.y + "}"); }
    sb.Append("],\"fog\":[" + string.Join(",", fog.Select(f => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))) + "]");
    sb.Append("}");
    File.WriteAllText(outp, sb.ToString());
    Console.WriteLine($"{loc}: {m.w}x{m.h}, gracz {game.player.x},{game.player.y}, obiekty {lv.objects.Count}, istoty {lv.actors.Count}");
    return 0;
  }
}
