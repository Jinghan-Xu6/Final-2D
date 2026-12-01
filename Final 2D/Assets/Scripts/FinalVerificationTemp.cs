#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FinalEditorProbe
{
    static readonly string Root=@"C:\Users\xxyiy\Documents\Codex\2026-11-24\https-outofmanna-itch-io-2d-final\work\final2";
    static string PathFor(string f)=>System.IO.Path.Combine(Root,f);
    static FinalEditorProbe(){EditorApplication.update+=Poll;}
    internal static void Log(string s)=>File.AppendAllText(PathFor("report.txt"),DateTime.Now.ToString("HH:mm:ss.fff")+" "+s+Environment.NewLine);
    static void Poll(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string p=PathFor("command.txt"); if(!File.Exists(p))return; string mode=File.ReadAllText(p).Trim();File.Delete(p);
        try{
            var scene=SceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/Main.unity" || scene.isDirty)throw new Exception("Active Main scene must be saved, actual="+scene.path+" dirty="+scene.isDirty);
            if(mode=="play"){SessionState.SetBool("week2-probe",true);Log("Entering Play Mode");EditorApplication.EnterPlaymode();}
            if(mode=="settings"){
                var t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Unity.Burst.Editor.BurstPlatformAotSettings")).First(z=>z!=null);
                var flags=BindingFlags.Static|BindingFlags.NonPublic;
                var obj=t.GetMethod("GetOrCreateSettings",flags).Invoke(null,new object[]{BuildTarget.WebGL});
                t.GetField("EnableBurstCompilation",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(obj,false);
                var json=(string)t.GetMethod("SerialiseOut",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,new object[]{BuildTarget.WebGL});
                File.WriteAllText(PathFor("BurstAotSettings_WebGL.json"),json);
                Log("Created standard Web player configuration");
            }
            if(mode=="build"){
                var opts=new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},target=BuildTarget.WebGL,locationPathName=PathFor("Web"),options=BuildOptions.None};
                var result=BuildPipeline.BuildPlayer(opts); Log("BUILD "+result.summary.result+" bytes="+result.summary.totalSize+" errors="+result.summary.totalErrors);
            }
        }catch(Exception e){Log("ERROR "+e);}
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartTest(){if(!SessionState.GetBool("week2-probe",false))return;SessionState.EraseBool("week2-probe");Application.runInBackground=true;Application.targetFrameRate=60;new GameObject("Final checks").AddComponent<FinalVerificationTemp>().mode="play";}
}
[DefaultExecutionOrder(10000)]
public class FinalVerificationTemp : MonoBehaviour
{
    internal string mode;
    Player player; Rigidbody2D rb; Animator anim; GameController game; ChecklistItemUI[] rows; Image[] checks;
    readonly HashSet<string> seen=new HashSet<string>();
    readonly Dictionary<KeyCode,string> native=new Dictionary<KeyCode,string>();
    Action<float,bool,bool> input; float direction; bool jump,kick; bool drive;
        int failures;
    AudioSource music;
    int noJumpWalkFrames, falseJumpFrames;
    bool checkWalk, observeFallingPress, fallingPressStayedDown;
    HashSet<int> blasts = new HashSet<int>();
    int blastSounds;
    int presentedEffects;
    void InspectFx()
    {
        foreach (var fx in Object.FindObjectsByType<TimedDestroy>(FindObjectsSortMode.None))
        {
            if (fx.name != "ItemExplosion(Clone)") continue;
            if (!blasts.Add(fx.GetHashCode())) continue;
            var sound=fx.GetComponent<AudioSource>();
            if(sound && sound.clip && sound.clip.name=="explosion" && sound.isPlaying) blastSounds++;
            if(fx.GetComponentInChildren<Animator>() && fx.GetComponentInChildren<SpriteRenderer>()) presentedEffects++;
        }
    }
    static void Log(string s)=>FinalEditorProbe.Log(s);
    static FieldInfo Field(Type t,string name)=>t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic);
    static T Member<T>(object target,string name)=>(T)Field(target.GetType(),name).GetValue(target);
    void Check(bool value,string label){if(!value)failures++;Log((value?"PASS ":"FAIL ")+label);}
    bool State(string name)=>anim.GetCurrentAnimatorStateInfo(0).IsName(name);
    void Update(){
        if(!player || !player.enabled)return;
                if(drive){
            float pre=rb.linearVelocity.y;
            input(direction,jump,kick);
            if(jump && observeFallingPress){fallingPressStayedDown=pre<0 && rb.linearVelocity.y<=0;Log("Falling input same-frame vy "+pre+" -> "+rb.linearVelocity.y);}
            jump=false;kick=false;
        }
        if(mode!="keys")return;
        foreach(var key in new[]{KeyCode.A,KeyCode.D,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.W,KeyCode.UpArrow,KeyCode.Space}){
            if(!Input.GetKeyDown(key))continue;
            var v=rb.linearVelocity;native[key]=$"{v.x:F1},{v.y:F1}";Log("KEY "+key+" velocity="+native[key]+" state="+anim.GetCurrentAnimatorStateInfo(0).shortNameHash);
        }
    }
    void LateUpdate(){InspectFx(); if(checkWalk && anim){noJumpWalkFrames++; if(State("CatJump"))falseJumpFrames++;} if(anim)foreach(string s in new[]{"CatIdle","CatWalk","CatJump","CatKick"})if(State(s))seen.Add(s);}
    IEnumerator Start(){
        yield return null;
        player=Object.FindAnyObjectByType<Player>();rb=player.GetComponent<Rigidbody2D>();anim=player.GetComponent<Animator>();
                game=Object.FindAnyObjectByType<GameController>();
        music=game.GetComponent<AudioSource>();
        yield return new WaitForSeconds(.4f);
        Check(music && music.clip && music.clip.name=="ChillLofiR" && music.loop && music.spatialBlend==0 && music.isPlaying, "BGM on start screen, looped and 2D");
        game.StartGame();
        input=(Action<float,bool,bool>)Delegate.CreateDelegate(typeof(Action<float,bool,bool>),player,player.GetType().GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic));
        if(mode=="keys"){
            Log("KEYS READY");
            float start=Time.time;while(Time.time-start<29 && native.Count<7)yield return null;
            Log("NATIVE "+string.Join(" | ",native.Select(k=>k.Key+"="+k.Value)));EditorApplication.ExitPlaymode();yield break;
        }
        drive=true;
        yield return new WaitForSeconds(.35f);
        var required=Member<List<GameObject>>(game,"_requiredKickItems");
        var hud=Object.FindAnyObjectByType<HUD>();
        rows=Member<List<ChecklistItemUI>>(hud,"_checklistItems").ToArray();
        checks=rows.Select(r=>Member<Image>(r,"_checkImage")).ToArray();
        Check(required.Count==2 && rows.Length==2 && required[0].name=="sushi1" && required[1].name=="toast" && rows.Select(r=>r._requiredItem).SequenceEqual(required),"two distinct assigned targets use Lists");
        Check(rows.All(r=>Member<Image>(r,"_itemImage").sprite==r._requiredItem.GetComponent<SpriteRenderer>().sprite) && !Marked(0) && !Marked(1),"matching icons, both unchecked");
        Rect row0=WorldRect((RectTransform)rows[0].transform),row1=WorldRect((RectTransform)rows[1].transform);
        Check(!row0.Overlaps(row1)&&row0.width>0&&row1.height>0 && row1.yMin>=0 && row0.xMax<=Screen.width+1,"checklist rows visible and separate");
        var time=Member<TextMeshProUGUI>(hud,"_timerText");var firstTime=time.text;
        float floorY=rb.position.y; float startX=rb.position.x;
        checkWalk=true; direction=-1;yield return new WaitForSeconds(.12f); direction=0;checkWalk=false;Check(noJumpWalkFrames>0 && falseJumpFrames==0,"flat ground never selected CatJump on the walking frames inspected");
        Check(rb.position.x<startX-.25f && player.GetComponent<SpriteRenderer>().flipX,"left movement and facing");
        yield return new WaitForSeconds(.1f);
        jump=true;yield return new WaitForSeconds(.16f);
        float before=rb.linearVelocity.y;jump=true;yield return new WaitForSeconds(.05f);
        Check(rb.position.y>floorY+.5f && rb.linearVelocity.y<before,"jump from floor; second press on ascent ignored");
        kick=true;yield return new WaitForSeconds(.12f);Check(State("CatKick"),"airborne kick animation");
        yield return new WaitForSeconds(.47f);Check(State("CatJump") || anim.IsInTransition(0),"returns from airborne kick to jump");
        float sampleLimit=Time.time+0.5f;
        while(rb.linearVelocity.y>=-0.5f && Time.time<sampleLimit) yield return null;
        float fallSpeed=rb.linearVelocity.y;var fallY=rb.position.y; observeFallingPress=true;jump=true;yield return new WaitForSeconds(.08f);
        observeFallingPress=false;Check(fallingPressStayedDown && rb.position.y<=fallY,"jump on descent ignored; before/after vy="+fallSpeed+"/"+rb.linearVelocity.y+" starting height="+(fallY-floorY));
        yield return new WaitForSeconds(.9f);Check(State("CatIdle") && Mathf.Abs(rb.position.y-floorY)<.15f,"landing returns to idle");
        var sushi=required[0].GetComponent<Collider2D>();var toast=required[1].GetComponent<Collider2D>();
        var nonTarget=GameObject.Find("items_7_17").GetComponent<Collider2D>();
        jump=true;direction=1;
        float deadline=Time.time+2;
        while(Time.time<deadline && rb.position.x<nonTarget.bounds.center.x+1.5f)yield return null;
        direction=0;yield return new WaitForSeconds(1.55f);
        yield return Approach(nonTarget,-1);
        kick=true;yield return new WaitForSeconds(.65f);
        Check(!Marked(0)&&!Marked(1)&&new[]{"_commonPoints","_uncommonPoints","_rarePoints"}.Sum(k=>Member<int>(game,k))>0,"left kick on a non-target leaves both target boxes empty");
        yield return Approach(sushi,1);
        Log("BEFORE sushi player="+rb.position+" target="+sushi.bounds.center);
        kick=true;yield return new WaitForSeconds(.1f);Check(Marked(0)&&!Marked(1),"right kick checks sushi only");
        Check(!sushi || sushi.attachedRigidbody.linearVelocity.x>0,"sushi launched right");
        // Land in the clear space on the left side of the low table.
        jump=true; direction=1;
        deadline=Time.time+2f;
        while(Time.time<deadline && rb.position.x<toast.bounds.center.x-1.45f)yield return null;
        direction=0;yield return new WaitForSeconds(1.55f);
        Log("ON SHELF player="+rb.position+" target="+toast.bounds.center);
        yield return Approach(toast,1);
        Log("BEFORE toast player="+rb.position+" target="+toast.bounds.center);
        kick=true;yield return new WaitForSeconds(.08f);Check(Marked(0)&&Marked(1),"kick checks toast, first check persists");
        Check(!toast || toast.attachedRigidbody.linearVelocity.x>0,"toast launched towards facing direction");
        // Step off the left edge of the same platform and try to jump before reaching the floor.
        direction=-1;deadline=Time.time+2;
        while(Time.time<deadline && rb.linearVelocity.y>=-1.5f)yield return null;
        direction=0;before=rb.linearVelocity.y;jump=true;yield return new WaitForSeconds(.04f);
        Check(before<0 && rb.linearVelocity.y<=0 && State("CatJump"),"walk off platform: falling animation and no air jump");
        yield return new WaitForSeconds(.55f);
        Check(seen.Count==4,"observed actual animator states: "+string.Join(",",seen));
        Check(time.text!=firstTime && time.text.StartsWith("Time: "),"visible timer counts down: "+firstTime+" -> "+time.text);
                Log("Route complete with "+time.text);drive=false;
        var counts=Object.FindAnyObjectByType<HUD>();
        int c=Member<int>(game,"_commonPoints"),u=Member<int>(game,"_uncommonPoints"),r=Member<int>(game,"_rarePoints");
        Check(c==1 && u==2 && r==3,"one normal kick of each rarity yields 1/2/3, got "+c+"/"+u+"/"+r);
        foreach(var pair in new[]{("_commonText","Common: 1"),("_uncommonText","Uncommon: 2"),("_rareText","Rare: 3")})
            Check(Member<TextMeshProUGUI>(counts,pair.Item1).text==pair.Item2,"HUD "+pair.Item2);
        yield return new WaitForSeconds(2.1f);
        Check(!sushi && !toast && !nonTarget, "all 3 actual kicked items were destroyed on impact");
        Check(blasts.Count==3 && blastSounds==3 && presentedEffects==3,"one visual effect and sound on each collision: "+blasts.Count+"/"+blastSounds+"/"+presentedEffects);
        Check(!Object.FindAnyObjectByType<TimedDestroy>(),"explosion visuals and audio roots finished and despawned");
        Check(music && music.isPlaying && music.time>0,"music advances in gameplay");
        var clock=Time.realtimeSinceStartup;
        while(player.enabled && Time.realtimeSinceStartup-clock<38f) yield return null;
        var over=Object.FindAnyObjectByType<GameOverUI>();
        Check(!player.enabled && over && Member<TextMeshProUGUI>(over,"_finalText").text=="Final score: 6","actual timeout displays Final score: 6");
        Check(music && music.isPlaying, "music still playing at game over");
Object.DontDestroyOnLoad(gameObject);game.RestartGame();
        yield return new WaitForSeconds(.3f);
        var fresh=Object.FindAnyObjectByType<HUD>();rows=Member<List<ChecklistItemUI>>(fresh,"_checklistItems").ToArray();
        checks=rows.Select(r=>Member<Image>(r,"_checkImage")).ToArray();
        Check(rows.Length==2&&!Marked(0)&&!Marked(1),"both checkboxes reset on replay");
                var game2=Object.FindAnyObjectByType<GameController>();game2.StartGame();player=Object.FindAnyObjectByType<Player>(); rb=player.GetComponent<Rigidbody2D>();anim=player.GetComponent<Animator>();
        input=(Action<float,bool,bool>)Delegate.CreateDelegate(typeof(Action<float,bool,bool>),player,player.GetType().GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic));
        yield return new WaitForSeconds(.4f);
        var itemSupport=GameObject.Find("items_7_17").GetComponent<Collider2D>();
        var catBody=player.GetComponent<Collider2D>();
        float footOffset=rb.position.y-catBody.bounds.min.y;
        rb.position=new Vector2(itemSupport.bounds.center.x,itemSupport.bounds.max.y+footOffset+.03f);
        rb.linearVelocity=Vector2.zero; Physics2D.SyncTransforms();
        yield return new WaitForSeconds(.45f);
        Check(itemSupport.IsTouching(catBody) && State("CatIdle"),"standing on a real kickable shows idle instead of a permanent jumping pose");
        drive=true; direction=1; noJumpWalkFrames=0; falseJumpFrames=0;checkWalk=true;
        yield return new WaitForSeconds(.045f);checkWalk=false;
        Check(noJumpWalkFrames>0 && falseJumpFrames==0 && State("CatWalk"),"walking across item starts CatWalk with no jump frames");
        direction=0;drive=false;
        Check(game2.GetComponent<AudioSource>().isPlaying && Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(x=>x.clip && x.clip.name=="ChillLofiR")==1,"one music source after replay");
        Log("DONE play failures="+failures);EditorApplication.ExitPlaymode();
    }
    bool Marked(int i)=>checks[i].sprite==Member<Sprite>(rows[i],"_filledCheckSprite");
    IEnumerator Approach(Collider2D item,int sign){
        var cat=player.GetComponent<Collider2D>();float until=Time.time+2;
        direction=sign;
        do {yield return null;}while(Time.time<until && sign*(item.bounds.center.x-cat.bounds.center.x)>cat.bounds.extents.x+item.bounds.extents.x+.12f);
        direction=0;yield return new WaitForSeconds(.04f);
    }
    Rect WorldRect(RectTransform t){
        var c=new Vector3[4];t.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);
    }
}
#endif
