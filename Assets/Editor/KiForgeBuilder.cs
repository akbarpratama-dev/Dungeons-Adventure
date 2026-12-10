using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Creates editable scene objects and binds their serialized references once in the editor.
public static class KiForgeBuilder
{
    const string Art = "Assets/Sprites/UI/Forge/";
    const string Decor = "Assets/Sprites/Obstacle and Other/Safe_Room_Ki_Lintang/01_Ki_Lintang_and_Decor/";
    static Font Font => AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Alagard/Alagard.ttf");
    static Sprite SpriteAt(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(key.Contains("/") ? key : Art + key + ".png");
    static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }
    static Image ArtBox(RectTransform r, string key)
    {
        var image = r.gameObject.AddComponent<Image>();
        image.sprite = SpriteAt(key);
        if (!image.sprite) throw new InvalidOperationException(key);
        image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.preserveAspect = image.type == Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }
    static RectTransform Box(Transform p, string key, int x, int y, int w, int h)
    {
        var r = Rect(p, key, x,y,w,h);
        ArtBox(r,key);
        return r;
    }
    static Text Label(Transform p, string value, int x,int y,int w,int h,int size, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var t = Rect(p, value == "" ? "Value" : value,x,y,w,h).gameObject.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.color = new Color32(52,31,28,255);
        t.alignment = align;
        t.text = value;
        t.raycastTarget = false;
        return t;
    }
    static Button ButtonAt(RectTransform r)
    {
        var img = r.GetComponent<Image>();
        img.raycastTarget = true;
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.selectedColor = c.highlightedColor = new Color(1,.84f,.52f);
        c.fadeDuration = .12f;
        b.colors = c;
        return b;
    }
    static Button Btn(Transform p,string title,int x,int y,int w,int h)
    {
        var r = Box(p,"forge_button",x,y,w,h);
        Label(r,title,2,0,w-4,h,17,TextAnchor.MiddleCenter);
        return ButtonAt(r);
    }
    static void Bind(Object target, params object[] fields)
    {
        var so = new SerializedObject(target);
        for (int i=0;i<fields.Length;i+=2)
        {
            var prop = so.FindProperty((string)fields[i]);
            if (fields[i+1] is Object[] list)
            {
                prop.arraySize = list.Length;
                for(int j=0;j<list.Length;j++) prop.GetArrayElementAtIndex(j).objectReferenceValue=list[j];
            }
            else prop.objectReferenceValue=(Object)fields[i+1];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static UIFade Fade(RectTransform r) => r.gameObject.AddComponent<UIFade>();
    static void Center(RectTransform r)
    {
        r.pivot = r.anchorMin = r.anchorMax = Vector2.one * .5f;
        r.anchoredPosition = Vector2.zero;
    }
    static void Stretch(RectTransform r)
    {
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero;
    }
    static void Portrait(Transform p,int w,int h)
    {
        Box(p,"portrait_ki_lintang",8,4,w-16,h-35);
        var plate=Box(p,"forge_name_plate",6,h-34,w-12,29);
        Label(plate,"Ki Lintang",0,0,w-12,29,18,TextAnchor.MiddleCenter);
    }
    static KiDialogueBox Dialogue(Transform canvas)
    {
        var box=Box(canvas,"forge_panel",0,0,886,164);
        box.anchorMin=box.anchorMax=box.pivot=new Vector2(.5f,0);
        box.anchoredPosition=new Vector2(0,16);
        var fade=Fade(box);
        Portrait(Box(box,"forge_panel_dark",6,6,156,152),156,152);
        var body=Label(box,"",178,12,397,132,23).gameObject.AddComponent<TypewriterText>();
        var opts=Rect(box,"Pilihan",578,9,298,145);
        var buttons=new Button[4]; var labels=new Text[4]; var highlights=new Image[4];
        for(int i=0;i<4;i++)
        {
            var r=Box(opts,"forge_row_selected",0,36*i,296,34);
            buttons[i]=ButtonAt(r); highlights[i]=r.GetComponent<Image>();
            labels[i]=Label(r,"",25,0,266,34,19);
        }
        var cursor=Box(opts,"icon_cursor",6,0,15,32);
        var next=Box(box,"icon_continue",838,130,24,18);
        next.anchorMin=next.anchorMax=next.pivot=Vector2.zero;
        next.anchoredPosition=new Vector2(840,8);
        var d=box.gameObject.AddComponent<KiDialogueBox>();
        Bind(d,"fade",fade,"body",body,"choicesFade",Fade(opts),"choiceButtons",buttons,"choiceLabels",labels,"choiceHighlights",highlights,"choiceCursor",cursor,"continueIcon",next);
        fade.SetVisibleImmediate(false);
        return d;
    }
    static ForgeUpgradeData Data(string id,string name,string desc,ForgeStat stat,string label,float[] values,int[] costs,Sprite icon)
    {
        const string dir="Assets/Data/Forge";
        if(!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets","Data");
        if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Data","Forge");
        var path=dir+"/"+id+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<ForgeUpgradeData>(path);
        if(existing) return existing;
        var d=ScriptableObject.CreateInstance<ForgeUpgradeData>();
        d.id=id; d.stat=stat; d.displayName=name; d.description=desc; d.statLabel=label;
        d.levelValues=values; d.costs=costs; d.icon=icon; d.showAsPercent=stat==ForgeStat.PowerSlash;
        if(d.showAsPercent) d.valueFormat="{0}%";
        AssetDatabase.CreateAsset(d,path);
        return d;
    }
    static RectTransform Chip(Transform p,int x,int y,int w,int h)
    {
        var chip=Box(p,"forge_chip",x,y,w,h);
        Box(chip,"Assets/Sprites/Items/item_nyr_crystal_green.png",6,3,h-6,h-6);
        return chip;
    }
    static Text Price(RectTransform chip)
    {
        int h=(int)chip.sizeDelta.y;
        var t=Label(chip,"",h,0,(int)chip.sizeDelta.x-h-4,h,18,TextAnchor.MiddleCenter);
        t.color=new Color32(255,228,168,255);
        return t;
    }
    static ForgeMenuUI Menu(Transform canvas, ForgeUpgradeData[] data)
    {
        var root=Rect(canvas,"Meja Tempa Lentera",0,0,0,0); Stretch(root);
        var fade=Fade(root);
        var bg=Rect(root,"Dungeon blur",0,0,0,0); Stretch(bg);
        var blur=bg.gameObject.AddComponent<ScreenBlurBackdrop>();
        var window=Box(root,"forge_panel",0,0,924,392); Center(window);
        var group=window.gameObject.AddComponent<CanvasGroup>();
        var title=Box(window,"forge_title_plank",180,8,555,49);
        Box(title,"icon_lantern",12,4,34,40);
        Box(title,"icon_lantern",509,4,34,40);
        var heading=Label(title,"Meja Tempa Lentera",46,0,463,49,30,TextAnchor.MiddleCenter);
        heading.color=new Color32(255,226,164,255);
        var money=Chip(window,748,13,105,38);
        var balance=Price(money);
        var close=Btn(window,"X",865,13,43,38);
        Portrait(Box(window,"forge_panel_dark",9,64,168,169),168,169);
        var speechBox=Box(window,"forge_row",9,236,168,145);
        var speech=Label(speechBox,"",11,8,146,129,17).gameObject.AddComponent<TypewriterText>();
        var menu=root.gameObject.AddComponent<ForgeMenuUI>();
        var serialized=new SerializedObject(menu);
        var rows=serialized.FindProperty("rows");
        rows.arraySize=4;
        var icons=new Sprite[]{data[0].icon,data[1].icon,data[2].icon,SpriteAt("icon_recovery")};
        for(int i=0;i<4;i++)
        {
            var row=Box(window,"forge_row",183,65+79*i,407,74);
            var b=ButtonAt(row);
            var icon=Rect(row,"Icon",10,10,50,52).gameObject.AddComponent<Image>(); icon.sprite=icons[i]; icon.preserveAspect=true; icon.raycastTarget=false;
            var cost=Chip(row,316,19,80,35);
            var prop=rows.GetArrayElementAtIndex(i);
            void Set(string field,Object obj) => prop.FindPropertyRelative(field).objectReferenceValue=obj;
            Set("button",b); Set("background",row.GetComponent<Image>());
            Set("nameText",Label(row,"",69,4,246,35,22));
            Set("subText",Label(row,"",69,38,140,28,17));
            Set("costChip",cost.gameObject); Set("costText",Price(cost));
            Set("maxText",Label(row,"Maksimal",313,16,88,40,16,TextAnchor.MiddleCenter));
            var pips=prop.FindPropertyRelative("pips"); pips.arraySize=3;
            for(int j=0;j<3;j++) pips.GetArrayElementAtIndex(j).objectReferenceValue=Box(row,"pip_empty",221+j*23,43,18,17).GetComponent<Image>();
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var det=Box(window,"forge_row",597,65,315,311);
        var di=Box(det,"icon_heart",14,14,42,42).GetComponent<Image>();
        var stat=Box(det,"forge_stat_box",12,163,291,57);
        var price=Chip(det,12,247,82,43);
        var action=Btn(det,"Tempa",100,247,202,43);
        Bind(menu,"root",fade,"windowGroup",group,"blur",blur,"crystalText",balance,"crystalChip",money,"kiSpeech",speech,"closeButton",close,
            "rowNormal",SpriteAt("forge_row"),"rowSelected",SpriteAt("forge_row_selected"),"rowIcons",icons,"pipFull",SpriteAt("pip_full"),"pipEmpty",SpriteAt("pip_empty"),
            "detailFade",Fade(det),"detailIcon",di,"detailName",Label(det,"",62,8,240,47,22),"detailLevel",Label(det,"",17,57,282,34,19),
            "detailDesc",Label(det,"",17,92,281,67,18),"detailStat",Label(stat,"",5,1,281,55,20,TextAnchor.MiddleCenter),
            "detailCostChip",price.gameObject,"detailCost",Price(price),"actionButton",action,"actionImage",action.GetComponent<Image>(),"actionLabel",action.GetComponentInChildren<Text>(),
            "buttonNormal",SpriteAt("forge_button"),"buttonDisabled",SpriteAt("forge_button_disabled"));
        for(int i=0;i<2;i++)
        {
            bool confirm=i==0;
            var popup=Box(root,"forge_panel",0,0,460,173); Center(popup);
            var t=Label(popup,"",13,12,434,45,24,TextAnchor.MiddleCenter);
            var body=Label(popup,"",14,60,432,42,20,TextAnchor.MiddleCenter);
            string prefix=confirm?"confirm":"info";
            Bind(menu,prefix+"Fade",Fade(popup),prefix+"Title",t,prefix+"Body",body);
            if(confirm) Bind(menu,"confirmYes",Btn(popup,"Ya",60,112,155,43),"confirmNo",Btn(popup,"Batal",245,112,155,43));
            else Bind(menu,"infoOk",Btn(popup,"OK",150,112,160,43));
        }
        fade.SetVisibleImmediate(false);
        return menu;
    }
    static SpriteRenderer Bubble(Transform npc,string key)
    {
        var go=new GameObject(key,typeof(SpriteRenderer));
        go.transform.SetParent(npc,false);
        var sr=go.GetComponent<SpriteRenderer>();
        sr.sprite=SpriteAt(Decor+key+".png");
        sr.sortingOrder=500;
        go.transform.localPosition=new Vector3(0,2.3f,0);
        go.transform.localScale=Vector3.one*(1.35f/sr.sprite.bounds.size.x);
        return sr;
    }
    [MenuItem("Dungeon/Install Ki Lintang Forge")]
    public static void Install()
    {
        var npc=GameObject.Find("001_Ki_Lintang_Front");
        var altar=GameObject.Find("026_Lantern_Altar");
        if(!npc || !altar || npc.GetComponent<KiLintangNPC>()) throw new InvalidOperationException("Open DungeonKastel with an unconfigured Ki Lintang.");
        foreach(string path in Directory.GetFiles(Art,"*.png"))
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            string n=Path.GetFileNameWithoutExtension(path);
            int border=n.StartsWith("forge_panel")?8:n=="forge_title_plank"?6:n.StartsWith("forge_")?4:0;
            imp.spriteImportMode=SpriteImportMode.Single; imp.spritePixelsPerUnit=16;
            imp.spriteBorder=Vector4.one*border; imp.filterMode=FilterMode.Point; imp.wrapMode=TextureWrapMode.Clamp;
            imp.mipmapEnabled=false; imp.textureCompression=TextureImporterCompression.Uncompressed;
            var settings=new TextureImporterSettings(); imp.ReadTextureSettings(settings); settings.spriteMeshType=SpriteMeshType.FullRect; imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
        var data=new[]{
            Data("vitality","Vitalitas","Tambah satu Heart maksimum dan isi satu Heart.",ForgeStat.Vitality,"Max Heart",new float[]{5,6,7},new[]{15,20},SpriteAt("icon_heart")),
            Data("power_slash","Tebasan Kuat","Tiap tebasan pedang menimbulkan lebih banyak damage.",ForgeStat.PowerSlash,"Damage",new[]{1f,1.2f,1.4f},new[]{20,25},SpriteAt("icon_slash")),
            Data("energy_reserve","Cadangan Stamina","Tambah kapasitas Daya untuk menebas dan mengelak.",ForgeStat.EnergyReserve,"Max Daya",new float[]{100,120,140},new[]{15,25},SpriteAt("icon_stamina"))};
        var c=new GameObject("Forge Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=c.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=25;
        var scaler=c.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(960,540); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand; scaler.referencePixelsPerUnit=16;
        var manager=npc.AddComponent<ForgeUpgradeManager>(); Bind(manager,"upgrades",data);
        var dialog=Dialogue(c.transform); var menu=Menu(c.transform,data);
        // Stand just behind the left edge of the altar, as in the room layout.
        npc.transform.position = altar.transform.position + new Vector3(-1.1f, 1.4f, 0);
        var point=new GameObject("Titik bicara").transform; point.SetParent(npc.transform,false);
        var bounds=altar.GetComponent<SpriteRenderer>().bounds;
        point.position=new Vector3(bounds.center.x,bounds.min.y-.4f,0);
        var prompt=Rect(npc.transform,"E Bicara",0,0,100,34);
        var world=prompt.gameObject.AddComponent<Canvas>(); world.renderMode=RenderMode.WorldSpace; world.sortingOrder=501;
        prompt.localPosition=new Vector3(1,4.4f,0);
        var content=Box(prompt,"forge_panel",0,0,100,34); content.localScale=Vector3.one;
        Box(content,"key_e",6,5,24,24); Label(content,"Bicara",33,0,62,34,19);
        // Scale the parent, so the animated child keeps unit scale.
        prompt.localScale=Vector3.one*.042f; var hint=Fade(content); hint.SetVisibleImmediate(false);
        var script=npc.AddComponent<KiLintangNPC>();
        Bind(script,"forge",manager,"dialogue",dialog,"forgeMenu",menu,"interactionPoint",point,"prompt",hint,
            "alertBubble",Bubble(npc.transform,"022_Alert_Bubble"),"talkBubble",Bubble(npc.transform,"021_Dialogue_Bubble"));
        var placeholder=GameObject.Find("Meja Tempa Lentera (M6)"); if(placeholder) placeholder.SetActive(false);
        EditorSceneManager.MarkSceneDirty(npc.scene);
        EditorSceneManager.SaveScene(npc.scene);
        AssetDatabase.SaveAssets();
    }
}
