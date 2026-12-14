# pozycje z podglądów: (obraz, u, v) -> współrzędne w wycinku Starego Kontynentu (3456x2784)
def conv(img,u,v):
    if img=="nw": return (u/0.901, v/0.901)
    if img=="ne": return (1248+u/0.9009, v/0.9009)
    if img=="s": return (480+u/0.6048, 1200+v/0.6048)
P = {
 # Ligort
 "jondur":("nw",395,545),"grassdren":("nw",362,728),"ankandil":("nw",528,735),"modre_wzgorza":("nw",540,680),"czarne_lustro":("nw",737,705),
 "kamienne_ostepy":("nw",300,860),"blizniacze_skaly":("nw",1030,745),"wilcze_bory":("nw",930,800),"hondfell":("nw",1185,858),
 "szepczace_rozlewisko":("nw",350,1030),"zlota_przystan":("nw",268,1092),"przylesie":("nw",857,1000),"hebanowe_moczary":("nw",740,1068),
 "marwen":("nw",1027,1178),"bezkresna_puszcza":("nw",780,1330),"kaldorn":("nw",1140,1350),"wrzosowe_wzgorza":("nw",420,1460),
 "zielona_gran":("nw",850,1520),"walendorn":("nw",1060,1530),"vindil":("s",233,348),"niltharen":("s",330,405),
 "evankan":("ne",140,1325),"arkwell":("ne",215,1420),"jesionowy_dwor":("ne",130,1490),"argent":("s",583,352),"atelborn":("ne",335,1225),
 # Galithia / północ
 "grody_drimharow":("ne",150,430),"gory_polnocne":("nw",1095,410),"tessedorn":("ne",111,542),"mglista_przelecz":("ne",175,820),"zelazny_fort":("ne",210,875),"kazallach":("ne",440,955),"durvan":("ne",420,1055),
 "slonogrod":("ne",617,748),"gravefell":("ne",900,860),"rubieze_umarlych":("ne",1050,905),"wrota_wymiarow":("ne",1200,690),
 "vanzir":("ne",810,1048),"lipowy_gaj":("ne",1025,1043),"wzgorza_sierot":("ne",1240,1000),"las_ostatniej_piesni":("ne",960,1130),
 "walenhall":("ne",775,1262),"wiedzmie_torfowiska":("ne",900,1262),
 # Ant-Ryian
 "zlota_knieja":("s",630,385),"elonhall":("s",683,458),"graven":("s",467,462),"cienista_skala":("s",535,512),"spekane_rowniny":("s",440,548),
 "wzgorza_kurhanow":("s",360,578),"krwawe_piora":("s",460,591),"martwe_kotliny":("s",545,605),"ashdath":("s",627,622),"barin_amal":("s",560,668),
 "dolina_kosci":("s",255,655),"brama_wisielcow":("s",410,640),"veymark":("s",360,708),"winna_przystan":("s",352,730),"wieze_pansusa":("s",190,712),
 "kazalfell":("s",285,748),"trzy_gardla":("s",245,800),"warsztat_prochmistrza":("s",225,784),"sztolnia_prochmistrza":("s",225,784),"bastion_sepow":("s",510,730),"szary_jezyk":("s",495,838),"wyspy_przekletych":("s",575,905),
 "czarny_brod":("s",795,513),"aethren":("s",820,632),"wichrowe_grzbiety":("s",880,705),"tharwern":("s",945,492),"korytarz_bogow":("s",925,432),
 "skrzydlata_twierdza":("s",895,378),"orle_gory":("s",790,320),"plemiona_murahinow":("s",830,458),"plaskowyz_cieni":("s",905,300),
 # Mardania
 "smocze_lasy":("s",1020,575),"granndil":("s",1160,532),"kentrahs":("s",1215,512),"amalren":("s",1222,405),"wzgorza_uciekinierow":("s",1320,508),
 "wietrzne_pustkowia":("s",1350,418),"xulvan":("s",1445,525),"pola_popielne":("s",1475,492),"placzacy_las":("s",1615,422),"gory_wschodnie":("s",1590,358),
 "wyspa_thadwen":("s",1762,448),
}
COORDS = {k: tuple(round(c) for c in conv(*v)) for k, v in P.items()}
if __name__ == "__main__":
    from PIL import Image, ImageDraw
    Image.MAX_IMAGE_PIXELS=None
    im = Image.open('/mnt/user-data/uploads/Arthalion wiki Claude/Załączniki (np. grafiki)/Mapa.jpg').crop((3936,384,3936+3456,384+2784))
    im.save('/home/claude/work/oldcont_full.jpg', quality=92)
    d = ImageDraw.Draw(im)
    for k,(x,y) in COORDS.items():
        d.ellipse((x-12,y-12,x+12,y+12), outline=(255,0,0), width=5)
        d.text((x+14,y-8), k, fill=(255,0,0))
    im.thumbnail((2000,2000)); im.save('/home/claude/work/coords_check.jpg', quality=85)
    print(len(COORDS))
