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
    const string Skin = Art + "KiLintang/";
    const string Decor = "Assets/Sprites/Obstacle and Other/Safe_Room_Ki_Lintang/01_Ki_Lintang_and_Decor/";
    static Font Font => AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Romulus/Romulus.ttf");
    static Sprite SpriteAt(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(
        key.StartsWith("skin/") ? Skin + key.Substring(5) + ".png"
        : key.Contains("/") ? key : Art + key + ".png");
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
    static Button Btn(Transform p,string title,int x,int y,int w,int h, string skin = "skin/button")
    {
        var r = Box(p,skin,x,y,w,h);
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
    static KiDialogueBox Dialogue(Transform canvas)
    {
        var box=Box(canvas,"skin/panel",0,0,886,164);
        box.anchorMin=box.anchorMax=box.pivot=new Vector2(.5f,0);
        box.anchoredPosition=new Vector2(0,16);
        var fade=Fade(box);
        Box(box,"skin/portrait_dialog",23,18,116,128);
        var body=Label(box,"",158,26,353,108,24,TextAnchor.UpperLeft).gameObject.AddComponent<TypewriterText>();
        var opts=Box(box,"skin/stat",523,17,340,130);
        const int choiceCapacity = 6;
        var buttons=new Button[choiceCapacity]; var labels=new Text[choiceCapacity]; var highlights=new Image[choiceCapacity];
        for(int i=0;i<choiceCapacity;i++)
        {
            var r=Box(opts,"skin/row_selected",5,4+31*i,330,30);
            buttons[i]=ButtonAt(r); highlights[i]=r.GetComponent<Image>();
            r.gameObject.AddComponent<SelectOnHover>();
            labels[i]=Label(r,"",28,0,297,30,22);
            labels[i].resizeTextForBestFit = true;
            labels[i].resizeTextMinSize = 15;
            labels[i].resizeTextMaxSize = 22;
            labels[i].horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        var cursor=Box(opts,"skin/cursor",9,4,17,30);
        var next=Box(box,"skin/continue",838,130,24,18);
        next.anchorMin=next.anchorMax=next.pivot=Vector2.zero;
        next.anchoredPosition=new Vector2(842,17);
        var d=box.gameObject.AddComponent<KiDialogueBox>();
        var settings = new SerializedObject(d);
        settings.FindProperty("continueBaseY").floatValue = 16;
        settings.ApplyModifiedPropertiesWithoutUndo();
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
        var chip=Box(p,"skin/chip",x,y,w,h);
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
        var window=Box(root,"skin/panel",0,0,924,392); Center(window);
        var group=window.gameObject.AddComponent<CanvasGroup>();
        var title=Box(window,"skin/title",20,16,707,46);
        var heading=Label(title,"Meja Tempa Lentera",108,0,491,46,30,TextAnchor.MiddleCenter);
        heading.color=new Color32(255,226,164,255);
        var money=Box(window,"skin/balance",741,21,105,36);
        money.GetComponent<Image>().preserveAspect = false;
        var balance=Price(money);
        var close=Btn(window,"X",859,21,43,36);
        Box(window,"skin/portrait_menu",22,72,156,168);
        var speechBox=Box(window,"skin/row",22,250,156,120);
        var speechLabel = Label(speechBox, "", 13, 12, 130, 96, 17, TextAnchor.UpperLeft);
        speechLabel.resizeTextForBestFit = true;
        speechLabel.resizeTextMinSize = 12;
        speechLabel.resizeTextMaxSize = 17;
        var speech = speechLabel.gameObject.AddComponent<TypewriterText>();
        var menu=root.gameObject.AddComponent<ForgeMenuUI>();
        var serialized=new SerializedObject(menu);
        var rows=serialized.FindProperty("rows");
        rows.arraySize=4;
        var icons=new Sprite[]{data[0].icon,data[1].icon,data[2].icon,SpriteAt("icon_recovery")};
        for(int i=0;i<4;i++)
        {
            var row=Box(window,"skin/row",190,72+76*i,400,70);
            var b=ButtonAt(row);
            row.gameObject.AddComponent<SelectOnHover>();
            var icon=Rect(row,"Icon",13,11,43,48).gameObject.AddComponent<Image>(); icon.sprite=icons[i]; icon.preserveAspect=true; icon.raycastTarget=false;
            var cost=Chip(row,307,18,80,34);
            var prop=rows.GetArrayElementAtIndex(i);
            void Set(string field,Object obj) => prop.FindPropertyRelative(field).objectReferenceValue=obj;
            Set("button",b); Set("background",row.GetComponent<Image>());
            Set("nameText",Label(row,"",66,4,235,34,22));
            Set("subText",Label(row,"",66,37,140,27,17));
            Set("costChip",cost.gameObject); Set("costText",Price(cost));
            Set("maxText",Label(row,"Maksimal",302,15,88,40,16,TextAnchor.MiddleCenter));
            var pips=prop.FindPropertyRelative("pips"); pips.arraySize=3;
            for(int j=0;j<3;j++) pips.GetArrayElementAtIndex(j).objectReferenceValue=Box(row,"pip_empty",211+j*23,41,18,17).GetComponent<Image>();
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var det=Box(window,"skin/panel",602,72,300,298);
        var di=Box(det,"icon_heart",27,26,36,36).GetComponent<Image>();
        var action=Btn(det,"Tempa",27,229,246,42);
        Bind(menu,"root",fade,"windowGroup",group,"blur",blur,"crystalText",balance,"crystalChip",money,"kiSpeech",speech,"closeButton",close,
            "rowNormal",SpriteAt("skin/row"),"rowSelected",SpriteAt("skin/row_selected"),"rowIcons",icons,"pipFull",SpriteAt("pip_full"),"pipEmpty",SpriteAt("pip_empty"),
            "detailFade",Fade(det),"detailIcon",di,"detailName",Label(det,"",73,22,200,44,22),"detailLevel",Label(det,"",27,70,246,28,19),
            "detailDesc",Label(det,"",27,105,246,110,17,TextAnchor.UpperLeft),
            "actionButton",action,"actionImage",action.GetComponent<Image>(),"actionLabel",action.GetComponentInChildren<Text>(),
            "buttonNormal",SpriteAt("skin/button"),"buttonDisabled",SpriteAt("skin/button_disabled"));
        for(int i=0;i<2;i++)
        {
            bool confirm=i==0;
            var popup=Box(root,"skin/panel",0,0,460,173); Center(popup);
            var t=Label(popup,"",24,16,412,51,22,TextAnchor.MiddleCenter);
            var body=Label(popup,"",24,68,412,33,19,TextAnchor.MiddleCenter);
            string prefix=confirm?"confirm":"info";
            Bind(menu,prefix+"Fade",Fade(popup),prefix+"Title",t,prefix+"Body",body);
            if(confirm) Bind(menu,"confirmYes",Btn(popup,"Ya",60,108,155,41),"confirmNo",Btn(popup,"Batal",245,108,155,41,"skin/button_plain"));
            else Bind(menu,"infoOk",Btn(popup,"OK",150,108,160,41));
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
    static GameObject CreateCanvas()
    {
        var c=new GameObject("Forge Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=c.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=25;
        var scaler=c.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(960,540); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand; scaler.referencePixelsPerUnit=16;
        return c;
    }

    static void ImportSkin()
    {
        foreach (string path in Directory.GetFiles(Skin, "*.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = Path.GetFileNameWithoutExtension(path);
            int border = name switch
            {
                "panel" => 20,
                "row" or "row_selected" or "stat" or "chip" => 12,
                "button" or "button_plain" or "button_disabled" => 13,
                _ => 0
            };
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.spriteBorder = name == "title" ? new Vector4(20, 8, 20, 8) : Vector4.one * border;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
    }

    [MenuItem("Dungeon/Refresh Ki Lintang UI")]
    public static void RefreshUI()
    {
        var npc = GameObject.Find("001_Ki_Lintang_Front");
        var oldCanvas = GameObject.Find("Forge Canvas");
        if (EditorApplication.isPlayingOrWillChangePlaymode || !npc || !oldCanvas
            || !npc.TryGetComponent<KiLintangNPC>(out var script)
            || !npc.TryGetComponent<ForgeUpgradeManager>(out var manager))
            throw new InvalidOperationException("Open the configured DungeonKastel in Edit Mode.");

        ImportSkin();
        var data = new ForgeUpgradeData[manager.Upgrades.Count];
        for (int i = 0; i < data.Length; i++) data[i] = manager.Upgrades[i];

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Refresh Ki Lintang UI");
        var canvas = CreateCanvas();
        Undo.RegisterCreatedObjectUndo(canvas, "Create Forge Canvas");
        var dialog = Dialogue(canvas.transform);
        var menu = Menu(canvas.transform, data);
        Undo.RecordObject(script, "Bind Ki Lintang UI");
        Bind(script, "dialogue", dialog, "forgeMenu", menu);
        var prompt = npc.transform.Find("E Bicara");
        if (prompt) Undo.DestroyObjectImmediate(prompt.gameObject);
        Undo.DestroyObjectImmediate(oldCanvas);
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(npc.scene);
    }

    [MenuItem("Dungeon/Install Ki Lintang Forge")]
    public static void Install()
    {
        var npc=GameObject.Find("001_Ki_Lintang_Front");
        var altar=GameObject.Find("026_Lantern_Altar");
        if(!npc || !altar || npc.GetComponent<KiLintangNPC>()) throw new InvalidOperationException("Open DungeonKastel with an unconfigured Ki Lintang.");
        ImportSkin();
        var data=new[]{
            Data("vitality","Vitalitas","Tambah satu Heart maksimum dan isi satu Heart.",ForgeStat.Vitality,"Max Heart",new float[]{5,6,7},new[]{15,20},SpriteAt("icon_heart")),
            Data("power_slash","Tebasan Kuat","Tiap tebasan pedang menimbulkan lebih banyak damage.",ForgeStat.PowerSlash,"Damage",new[]{1f,1.2f,1.4f},new[]{20,25},SpriteAt("icon_slash")),
            Data("energy_reserve","Cadangan Stamina","Tambah kapasitas Daya untuk menebas dan mengelak.",ForgeStat.EnergyReserve,"Max Daya",new float[]{100,120,140},new[]{15,25},SpriteAt("icon_stamina"))};
        var c=CreateCanvas();
        var manager=npc.AddComponent<ForgeUpgradeManager>(); Bind(manager,"upgrades",data);
        var dialog=Dialogue(c.transform); var menu=Menu(c.transform,data);
        // Stand just behind the left edge of the altar, as in the room layout.
        npc.transform.position = altar.transform.position + new Vector3(-1.1f, 1.4f, 0);
        var point=new GameObject("Titik bicara").transform; point.SetParent(npc.transform,false);
        var bounds=altar.GetComponent<SpriteRenderer>().bounds;
        point.position=new Vector3(bounds.center.x,bounds.min.y-.4f,0);
        var script=npc.AddComponent<KiLintangNPC>();
        Bind(script,"forge",manager,"dialogue",dialog,"forgeMenu",menu,"interactionPoint",point,
            "alertBubble",Bubble(npc.transform,"022_Alert_Bubble"),"talkBubble",Bubble(npc.transform,"021_Dialogue_Bubble"));
        var placeholder=GameObject.Find("Meja Tempa Lentera (M6)"); if(placeholder) placeholder.SetActive(false);
        EditorSceneManager.MarkSceneDirty(npc.scene);
        EditorSceneManager.SaveScene(npc.scene);
        AssetDatabase.SaveAssets();
    }
}
