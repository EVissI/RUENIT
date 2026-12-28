using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Diagnostics;
using System.Collections.Generic;
static class Check{
 public static int Run(){
  var engine=Store.Engine;var lines=new List<string>();int bad=0;
  void Test(bool ok,string name){lines.Add(name+" "+(ok?"PASS":"FAIL"));if(!ok)bad++;}
  string Apply(string s,Profile p,bool allow=true){
   var c=engine.Decide(s,p,allow);return c==null?s:s[..^c.Before.Length]+c.After;
  }
  foreach(var (input,expected) in new (string,string)[]{
   ("Првиет helo не исправляеет keybaord","Привет hello не исправляет keyboard"),
   ("зайитсь","займитесь"),("разраотка","разработка"),("goverment","government"),("languge","language"),
   ("приложе ния","приложения"),("cellu lar","cellular"),
   ("сегодя","сегодня"),("как испраить","как исправить"),("добавить возмжнсть","добавить возможность"),
   ("communcaton","communication"),("infrmtion","information"),("a messge","a message"),
   ("Лиза написла сообщение","Лиза написала сообщение"),("из элктричик","из электрички"),
   ("I wnat to go hmoe","I want to go home"),("I am wroking","I am working"),
   ("мы встре тимся","мы встретимся"),("exp erience","experience"),
   ("Првиет","Привет"),("привт","привет"),("превет","привет"),("привеь","привет"),
   ("исправлят","исправляет"),("исправляеет","исправляет"),("фикалиях","фекалиях"),
   ("спасбо","спасибо"),("пожалуста","пожалуйста"),("севодня","сегодня"),("привееет","привет"),
   ("првиет как длеа","привет как дела"),("ПРИВТ","ПРИВЕТ"),("рпивеь","привет"),
   ("програмирование","программирование"),("автоиспарвленеи","автоисправление"),
   ("не испрвлят","не исправляет"),("хочу исправлят","хочу исправлять"),
   ("вы исправляеет","вы исправляете"),("в тестовм","в тестовом"),
   ("helo","hello"),("teh","the"),("HELLLO","HELLO"),("wrold","world"),("recieve","receive"),
   ("definately","definitely"),("tomorow","tomorrow"),("speling","spelling"),("wierd","weird"),
   ("autocorrceiton","autocorrection"),("say hellp","say hello"),("please hellp","please help"),
   ("sya hellp","say hello"),("cold berr","cold beer"),("polar berr","polar bear"),
   ("gjrf;tn","покажет"),("ltkf.","делаю"),("ghbdtn,","привет,"),("ghbdtn.","привет."),
   ("XxDragonx","XxDragonx"),("Zzbunnyzz","Zzbunnyzz"),
   ("Ксения Данил Артём","Ксения Данил Артём"),("HELO RUENIT SQL","HELO RUENIT SQL"),
   ("описка приёмка сетевой отладка","описка приёмка сетевой отладка"),
   ("parser plugins misspelling","parser plugins misspelling"),("смешaнный CamelCase","смешaнный CamelCase"),
   ("https://example.org/teh","https://example.org/teh"),("user_name@domain.test","user_name@domain.test"),
   ("првиет_42","првиет_42"),("v1.2.3","v1.2.3"),("3,14","3,14"),
   ("[eq","хуй"),(",kz","бля"),(",kznm","блять"),("gbpltw","пиздец"),("pft,fk","заебал"),("`,fysq","ёбаный"),
   ("пизедц","пиздец"),("заебла","заебал"),("скуа","сука"),("fcuk","fuck"),("ыруш","ыруш"),
   ("duck","duck"),("ship","ship"),("сук","сук"),("сумка","сумка"),("бляха","бляха"),("abc","abc")}){
    var stream=new Session(engine);string actual="";
    foreach(char key in input+" "){
     actual+=key;var change=stream.Type(key,new(),0,true);
     if(change!=null)actual=actual[..^change.Before.Length]+change.After;
    }
    Test(actual==expected+" ","stream "+input);
  }
  Test(Apply("[eq ",new(){Layout=false})=="[eq "&&Apply("fcuk ",new(){Spell=false})=="fcuk ","colloquial toggles");
  var excluded=new Profile();excluded.Rules["првиет"]="";
  Test(Apply("Првиет ",excluded)=="Првиет "&&Apply("Првиет ",new(){Spell=false})=="Првиет ","typo opt out");
  Test(Apply("teh ",new(){Pause=true})=="teh "&&Apply("teh ",new(),false)=="teh ","blocked spelling");
  string Stream(string input,Profile options){
   string result="";var session=new Session(engine);
   foreach(char c in input+" "){
    result+=c;
    var correction=session.Type(c,options,0,true);
    if(correction!=null){
     if(!result.EndsWith(correction.Before,StringComparison.Ordinal))throw new InvalidDataException();
     result=result[..^correction.Before.Length]+correction.After;
    }
   }
   return result.TrimEnd();
  }
  foreach(string sentence in new[]{
   "щас скину билд в дискорд","афк пати рейд лут респаун","блин это баг а не фича","блять ну и хуй с ним",
   "кек лол имхо норм","пуш коммит ревью деплой фикс","вот ссылка https://example.org/dev",
   "git push origin main","nginx redis postgres docker","ggwp afk brb lol","shit that was close",
   "we need a patch for the frontend","check the webhook in github","@user_42 #dev RUENIT","патч для Steam и Discord"
  })Test(Stream(sentence,new())==sentence,"chat "+sentence);
  foreach(var pair in new (string source,string corrected)[]{
   ("keyboard Првиет","keyboard Привет"),("привет Wrold","привет World"),
   ("Мне нжно пять мнут.","Мне нужно пять минут."),
   ("мы собрали много иныормации","мы собрали много информации"),
   ("I have a good freind","I have a good friend"),
   ("I am going to th office","I am going to the office"),
   ("we are gong to the park","we are going to the park"),
   ("он работает в офисе","он работает в офисе"),
   ("змлю","землю"),("шурм","штурм"),("читать по тому же плану","читать по тому же плану"),
   ("я уже давно хотел посмотреть на змлю","я уже давно хотел посмотреть на землю"),
   ("I have ben there","I have been there"),("the red hat was there","the red hat was there"),
   ("the history of the world is a complex subjct","the history of the world is a complex subject"),
   ("at the end of the year we hav e time","at the end of the year we have time")
  })Test(Stream(pair.source,new())==pair.corrected,"context "+pair.source);
  Test(Stream("Првиет не испрвлят helo autocorrceiton",new())=="Привет не исправляет hello autocorrection","reset at script boundary");
  Test(Stream("обсудим это с жугими людьми",new())=="обсудим это с другими людьми","double Russian context");
  Test(Stream("the liberaloation of trade",new())=="the liberalization of trade","double English context");
  Test(Stream("это стоило 50 млн. рублей",new())=="это стоило 50 млн. рублей","abbreviation before currency");
  var special=new Profile();special.Personal.Add("жугими");
  Test(Stream("обсудим это с жугими людьми",special)=="обсудим это с жугими людьми","personal word in lookback");
  Test(Stream("the liberaloation of trade",new(){Spell=false})=="the liberaloation of trade","forest disabled");
  var boostUndo=new Session(engine);
  foreach(char c in "риск жкалации ")boostUndo.Type(c,new(),0,true);
  Test(boostUndo.Undo(1,true)==new Change("жкалации ","эскалации "),"restore double error");
  const string whales="Синий кит является крупнейшим животным на планете. Киты обитают во всех океанах. Масса взрослого ";
  Test(Stream(whales+"кта",new())==whales+"кита","topic Russian repeated lemma");
  Test(Stream("океан море глубина я вижу кта",new())=="океан море глубина я вижу кита","topic associations");
  Test(Stream("лапы и шерсть я увидел кта",new())=="лапы и шерсть я увидел кота","topic contrary associations");
  Test(Stream("the park has a seat I saw a bech",new())=="the park has a seat I saw a bench","topic English bench");
  Test(Stream("the beach has sand and waves I saw a bech",new())=="the beach has sand and waves I saw a beach","topic English beach");
  Test(Stream("кот и кот. А теперь кит и киты я увидел кта",new()).EndsWith("кита"),"switch to whales");
  Test(Stream("кит и кит. А теперь кот и коты я увидел кта",new()).EndsWith("кота"),"switch to cats");
  const string lead="кит и кит и я увидел ";
  Test(Stream(lead+"кта",new(){Topics=false})==lead+"кота","topic disabled");
  Test(Stream(lead+"кота",new())==lead+"кота","valid noun left intact");
  var topic=new Session(engine);var policy=new Profile();
  void Feed(string input,int time=1){foreach(char key in input)topic.Type(key,policy,time,true);}
  Feed(lead+"кота ");topic.Propose(policy,2);
  Test(topic.Hint==new Change("кота ","кита "),"valid noun Tab suggestion");
  Test(topic.Accept(policy,3)==new Change("кота ","кита ")&&topic.Undo(4,true)?.Before=="кота ","topic Tab then F8");
  Feed(lead+"кота.");topic.Propose(policy,2);
  Test(topic.Hint?.After=="кита.","topic punctuation");
  policy.Topics=false;
  Test(topic.Accept(policy,3)==null,"disabled before confirmation");
  policy.Topics=true;topic.Clear();
  Feed("кит и киты");topic.NewLine(policy,2,true);
  Feed("я увидел кта ",3);
  Test(topic.Last?.After=="кита "&&topic.Undo(4,true)?.Before=="кта ","new paragraph and undo");
  Feed("кит и киты ");topic.Clear();Feed("я увидел кта ");
  Test(topic.Last?.After=="кота ","topic reset after focus change");
  topic.Clear();Feed("кит и киты ");Feed("я увидел кта ",15001);
  Test(topic.Last?.After=="кота ","topic idle expiry");
  topic.Clear();Feed("кит и киты ");topic.Type(' ',policy,2,false);Feed("я увидел кта ",3);
  Test(topic.Last?.After=="кота ","topic reset on denial");
  topic.Clear();Feed("кит и киты ");policy.Pause=true;Feed(" ");policy.Pause=false;Feed("я увидел кта ");
  Test(topic.Last?.After=="кота ","topic reset on pause");
  topic.Clear();Feed("кит и киты ");policy.Topics=false;Feed("и ");policy.Topics=true;Feed("я увидел кта ");
  Test(topic.Last?.After=="кота ","topic reset on disable");
  var isolated=new Session(engine);
  Feed("кит и киты ");
  foreach(char c in "я увидел кта ")isolated.Type(c,policy,1,true);
  Test(isolated.Last?.After=="кота ","independent field");
  topic.Clear();Feed("кит и киты ");Feed(string.Concat(Enumerable.Repeat("и ",180)));Feed("я увидел кта ");
  Test(topic.Last?.After=="кита ","document horizon");
  topic.Clear();Feed("кит и киты ");Feed(string.Concat(Enumerable.Repeat("и ",1500)));Feed("я увидел кта ");
  Test(topic.Last?.After=="кота ","bounded topic counters");
  Test(!System.Text.Json.JsonSerializer.Serialize(policy).Contains("кит"),"no topic words in profile");
  policy.Personal.Add("кота");topic.Clear();Feed(lead+"кота ");topic.Propose(policy,2);
  Test(topic.Hint==null,"no topic suggestion on personal words");
  var assistance=new Profile{Adapt=true};
  var hints=new Session(engine);
  foreach(char c in "tesr ")hints.Type(c,assistance,0,true);
  hints.Propose(assistance,0);
  Test(hints.Hint?.After=="tear ","optional spelling suggestion");
  var accepted=hints.Accept(assistance,100);
  Test(accepted?.After=="tear "&&hints.Undo(200,true)?.Before=="tesr ","accept and undo");
  assistance.Confirm(accepted);
  var saved=System.Text.Json.JsonSerializer.Serialize(assistance);
  Test(!saved.Contains("tesr")&&!saved.Contains("tear")&&!saved.Contains("counts"),"no input or preferences on disk");
  assistance.Adapt=false;
  hints.Clear();
  foreach(char c in "tht ")hints.Type(c,assistance,0,true);
  hints.Propose(assistance,0);
  Test(hints.Hint!=null&&hints.Accept(assistance,8000)==null,"expired suggestion");
  hints.Clear();Test(hints.Hint==null,"clear suggestion");
  Test(Stream("tht you",new())=="that you","right neighbour");
  var excludedLeft=new Profile();excludedLeft.Personal.Add("tht");
  Test(Stream("tht you",excludedLeft)=="tht you","protected earlier word");
  Test(Stream("я иду дамой",new())=="я иду домой"&&Stream("с дамой",new())=="с дамой","motion homophone");
  Test(Stream("прив ет",new())=="привет"&&Stream("howareyou",new())=="how are you","word boundaries");
  Test(Stream("тиммейт ggwp GitHub",new())=="тиммейт ggwp GitHub","domain terms");
  var strong=new Profile{Strength=3};
  foreach(var (input,expected) in new (string,string)[]{
   ("првт как дла","привет как дела"),("пжалуцста памаги","пожалуйста помоги"),
   ("яужедомойиду","я уже домой иду"),("при вет","привет"),("спаси бо","спасибо"),
   ("пpивeт","привет"),("Привееееет","Привет"),("я незнаю что мне делоть","я не знаю, что мне делать"),
   ("я хочу спать но не могу уснуль","я хочу спать, но не могу уснуть"),
   ("я хочу исправлят","я хочу исправлять"),("спасибо за помщь","спасибо за помощь"),
   ("мы сейчас пшем","мы сейчас пишем"),("она сейчас пшет","она сейчас пишет"),
   ("вы сейчас исправляеет","вы сейчас исправляете"),("я сейчас рбаотаю","я сейчас работаю"),
   ("hel lo","hello"),("key board","keyboard"),("howareyou","how are you"),("thankyou","thank you"),
   ("jr;;p","hello"),("hеllo","hello"),("hellllllo","hello"),("thnks","thanks"),
   ("we are wroking","we are working"),("i am workng","i am working"),("please hlp","please help"),
   ("https://example.org/teh","https://example.org/teh"),("user_name@domain.test","user_name@domain.test"),
   ("TestSuite_v42","TestSuite_v42"),("XxDragonx","XxDragonx"),("3,14","3,14"),("привет мир","привет мир"),
   ("hello world","hello world"),("RUENIT","RUENIT"),("git status","git status")
  })Test(Stream(input,strong)==expected,"extended "+input);
  foreach(var term in new[]{"незабудь","неудаляй","неоткрывай","notworking","notready"}){
   foreach(int strength in new[]{1,2,3}){
    var outcome=Stream(term,new(){Strength=strength});
    Test(outcome.StartsWith(term.StartsWith("не")?"не":"not",StringComparison.Ordinal),"negation retained "+term+" "+strength);
   }
  }
  Test(Stream("Серёгой,",strong)=="Серёгой,","capitalized name at boundary");
  Test(Stream("над Серёгой",strong)=="над Серёгой","capitalized name after preposition");
  Test(Stream("Првиет хочу исправлят sya hellp RUENIT исправляеет",new())==
       "Привет хочу исправлять say hello RUENIT исправляет","language switch inside long phrase");
  Test(Stream("хочу исправлят",strong)=="хочу исправлять","infinitive");
  Test(Stream("првт как дла howareyou",strong)=="привет как дела how are you","chain");
  Test(Stream("helloworld",new(){Strength=0})=="helloworld","conservative");
  Test(Stream("howareyou",new(){Strength=2})=="how are you","split");
  Test(Stream("какдела",new(){Strength=3,Spell=false})=="какдела","advanced disabled");
  var personal=new Profile();personal.Personal.Add("Lunavo");personal.Personal.Add("Тумарик");
  Test(Stream("Lunvao Тумаирк",personal)=="Lunavo Тумарик","personal nearby");
  Test(Stream("Lunavo Тумарик",personal)=="Lunavo Тумарик","personal exact");
  strong.Rules["при"]="";
  Test(Stream("при вет",strong)=="при вет","join exclusion");
  foreach(var pair in new[]{("пощ","чиним","починим"),("тш","ретьем","третьем"),("cx","ounts","counts"),("kx","itchen","kitchen"),("клавиу","атруа","клавиатура")}){
   var s=new Session(engine);var p=new Profile();string output=pair.Item1[..^1];
   foreach(char c in pair.Item1)s.Type(c,p,0,true);
   Test(s.Backspace(),"tracked deletion");
   foreach(char c in pair.Item2+" "){
    output+=c;var correction=s.Type(c,p,0,true);
    if(correction!=null)output=output[..^correction.Before.Length]+correction.After;
   }
   Test(output==pair.Item3+" ","word after backspace "+pair.Item3);
  }
  int i=0;
  foreach(var row in JsonNode.Parse(File.ReadAllText("fixtures/cases.json")).AsArray()){
   var p=new Profile{Pause=row["paused"]!=null};
   if(row["never"]!=null)p.Rules["щас"]="";
   Test(Apply((string)row["input"],p,row["field"]==null&&row["focusChanged"]==null)==(string)row["expected"],"fixture "+ ++i);
  }
  Test(Apply("ghbdtn ",new(){Layout=false})=="ghbdtn "&&Apply("првиет ",new(){Spell=false})=="првиет "&&Apply("да,нет ",new(){Punctuation=false})=="да,нет "&&Apply("А. да ",new(){Caps=false})=="А. да ","toggles");
  var profile=new Profile();profile.Rules[";sig"]="one\r\ntwo";profile.Rules["two"]="three";
  Test(Apply(";sig ",profile)=="one\r\ntwo ","expansion");
  profile.Rules["ghbdtn"]="";Test(Apply("ghbdtn ",profile)=="ghbdtn ","exclude");
  var session=new Session(engine);foreach(char c in "ghbdtn ")session.Type(c,new(),0,true);
  Test(session.Undo(15000,true)==null,"timeout");
  var joined=new Session(engine);
  foreach(char c in "cellu lar ")joined.Type(c,new(),0,true);
  Test(joined.Undo(1,true)?.After=="cellular ","joined correction undo");
  var cleared=new Session(engine);
  foreach(char c in "cellu ")cleared.Type(c,new(),0,true);
  cleared.Clear();
  foreach(char c in "lar ")cleared.Type(c,new(),1,true);
  Test(cleared.Last?.After!="cellular ","fragment cleared on focus loss");
  Test(Stream("мы уже отправли вам собщение",new())=="мы уже отправили вам сообщение","keep plural after next word");
  Test(Stream("я хотела исправлят опечатки",new())=="я хотела исправлять опечатки","infinitive after past modal");
  Test(Stream("она купила новую кнгу",new())=="она купила новую книгу","noun form after adjective");
  Test(Stream("мы приехали на машне",new())=="мы приехали на машине","preposition agreement");
  Test(Stream("I hope yu are here",new())=="I hope you are here","short fragment with both neighbours");
  Test(Stream("She bought a beautifl dress",new())=="She bought a beautiful dress","missing vowel in phrase");
  Test(Stream("I amgoing home",new())=="I am going home","lost space after auxiliary");
  Test(Stream("сегодня ябуду дома",new())=="сегодня я буду дома","lost space after pronoun");
  Test(Stream("это оооочень хорошо",new())=="это оооочень хорошо","keep emphasis during lookback");
  Test(Stream("это так. потом напишу",new())=="это так. потом напишу","respect lowercase writing");
  Test(Stream("Это так. потом напишу",new())=="Это так. Потом напишу","preserve capitals in prose");
  Test(Stream("коммиты и билды",new())=="коммиты и билды","inflected terms");
  Test(Stream("these schemas are valid",new())=="these schemas are valid","technical plural");
  Test(Stream("I really apreciate your recomendtion",new())=="I really appreciate your recommendation","multiple real edits");
  var refusal=new Session(engine);
  var automatic=new Profile();
  void Retry(long time){foreach(char c in "првиет ")refusal.Type(c,automatic,time,true);}
  Retry(20);Test(refusal.Undo(21,true)?.Before=="првиет ","first refusal");
  Retry(22);Test(refusal.Undo(23,true)?.Before=="првиет ","second refusal");
  Retry(24);Test(refusal.Last==null,"refusal suppresses next replacement");
  refusal.Clear();Retry(26);Test(refusal.Last?.After=="привет ","focus reset after refusals");
  refusal.Undo(27,true);Retry(30);refusal.Undo(31,true);Retry(16032);
  Test(refusal.Last?.After=="привет ","refusal timeout");
  var grammatical=new Session(engine);
  foreach(char c in "я хочу купит ")grammatical.Type(c,automatic,10,true);
  grammatical.Propose(automatic,11);
  Test(grammatical.Last==null&&grammatical.Hint?.After=="купить ","valid verb waits for confirmation");
  Test(grammatical.Accept(automatic,12)?.After=="купить "&&grammatical.Undo(13,true)?.Before=="купит ","confirm proposed infinitive then undo");
  var noEdit=new Profile();
  noEdit.Personal.Add("кнгу");
  Test(Stream("новую кнгу",noEdit)=="новую кнгу","personal entry before natural reranking");
  var snippets=new Profile();
  snippets.Rules["schemas"]="schema list";
  Test(Stream("schemas",snippets)=="schema list","user expansion has priority");
  Test(Stream("I hope yu are here",new(){Spell=false})=="I hope yu are here","short correction off");
  Test(Stream("сегодня ябуду дома",new(){Pause=true})=="сегодня ябуду дома","pause natural engine");
  Test(Stream(string.Concat(Enumerable.Repeat("Првиет helo не исправляеет keybaord ",6)).TrimEnd(),new())==
       string.Concat(Enumerable.Repeat("Привет hello не исправляет keyboard ",6)).TrimEnd(),"repeated mixed phrases keep spelling");
  Test(Stream("мы вчера купил машину",new())=="мы вчера купили машину","plural across adverb");
  Test(Stream("я хочу купит машину",new())=="я хочу купить машину","wait for object");
  Test(Stream("он завтра купит машину",new())=="он завтра купит машину","future unchanged");
  Test(Stream("I want too buy",new())=="I want to buy","delayed English to");
  Test(Stream("I want too much",new())=="I want too much","English degree unchanged");
  Test(Stream("I want too buy",new(){Scenarios=false})=="I want to buy","correction independent of costumes");
  Test(Stream("Добрый день, напрвляю вам докумнты на согласовние",new())=="Добрый день, направляю вам документы на согласование","business spelling");
  foreach(string snippet in new[]{"бляяя я щас зарейджу у меня опять фпс просел","блин у меня опять крашится приложение после вызова getUserData()","git checkout featre","npm install helo","I use `var helo = 1` here","gg wp afk","what a game lol","ОМГ!!! ЩАС!!!"}){
   Test(Stream(snippet,new())==snippet,"keep register "+snippet);
  }
  Session Play(string line,int delay=100,WritingMode? mode=null){
   var s=new Session(engine){Preset=mode,Field=FieldKind.Pad};
   long tick=20;
   foreach(char ch in line+" ")s.Type(ch,automatic,tick+=delay,true);
   return s;
  }
  foreach(var pair in new (string text,WritingMode mode)[]{
   ("lol hey dude",WritingMode.Chat),("в рейде хил и танк",WritingMode.Game),
   ("dear colleagues attached invoice",WritingMode.Formal),("const cacheName = getData()",WritingMode.Code),
   ("код функции API",WritingMode.Mixed),("OMG!!!",WritingMode.Emotion),
   ("according to the research data however the evidence is clear and the conclusion follows",WritingMode.Prose)
  })Test(Play(pair.text).Modes.HasFlag(pair.mode),"mode "+pair.mode);
  var quick=Play("we type very quickly now",39);
  Test(quick.Modes.HasFlag(WritingMode.Fast),"fast mode");
  Test(quick.Act==RabbitAct.Chase,"chase fast typing");
  Test(Play("OMG!!!").Act==RabbitAct.Nerves,"emotional reaction");
  Test(Play(string.Join(" ",Enumerable.Repeat("word",22)),150).Act==RabbitAct.Coffee,"long text coffee");
  foreach(var mode in new[]{WritingMode.Game,WritingMode.Code,WritingMode.Formal})
   Test(Play("sample text",120,mode).Act==RabbitAct.Normal,"no costumes "+mode);
  quick.Expire(40000);Test(quick.Modes==WritingMode.None,"scene expiry");
  var mixed=Play("lol блин dota рейд фпс");
  Test(mixed.Modes.HasFlag(WritingMode.Game|WritingMode.Mixed|WritingMode.Chat),"overlapping modes");
  mixed.Clear();Test(mixed.Act==RabbitAct.Normal&&mixed.Modes==WritingMode.None,"scene clear");
  mixed=Play("lol gg wp",100,WritingMode.Formal);
  Test(mixed.Modes==WritingMode.Formal,"preset override");
  mixed.Type(' ',automatic,1000,false);Test(mixed.Modes==WritingMode.None,"denied field clears mode");
  var later=Play("I want too buy");
  Test(later.Undo(2000,true)?.Before=="too buy ","delayed undo exact");
  foreach(var sample in new (string typed,string gold)[]{
   ("пишу сообение","пишу сообщение"),("как испвить ошибку","как исправить ошибку"),
   ("купили билы домой","купили билеты домой"),("I use a keybod","I use a keyboard"),
   ("check your compur","check your computer"),("read this sentce","read this sentence"),
   ("I have a apple","I have an apple"),("he is an good friend","he is a good friend"),
   ("a university","a university"),("an hour","an hour"),("git checkout keybod","git checkout keybod")
  }){
   string result=Stream(sample.typed,new());
   Test(result==sample.gold,"union "+sample.typed);
   Test(result==Stream(sample.typed,new(){Scenarios=false}),"costume independence "+sample.typed);
  }
  var outfitOff=new Session(engine);
  foreach(var ch in "gg wp raid ")outfitOff.Type(ch,new(){Scenarios=false},200,true);
  Test(outfitOff.Act==RabbitAct.Normal&&outfitOff.Modes==WritingMode.None,"costumes off");
  Test(Play("I have a apple").Undo(2000,true)?.Before=="a apple ","undo delayed article");
  Test(Play("I use a keybod").Undo(2000,true)?.Before=="keybod ","undo two missing");
  var except=new Profile();except.Personal.Add("keybod");
  Test(Stream("I use a keybod today",except)=="I use a keybod today","union respects personal word");
  Test(Stream("пишу сообение",new(){Spell=false})=="пишу сообение","union respects disabled spelling");
  Test(Stream("как испвить ошибку",new(){Pause=true})=="как испвить ошибку","union respects pause");
  var reverted=new Change("ghbdtn ","привет ","ru");
  Test(DesktopAccess.RevertAfterDelete(reverted,"до привет ","до привет",false)==new Change("привет","ghbdtn"),"external undo after delimiter");
  Test(DesktopAccess.RevertAfterDelete(reverted,"Привет ","Привет",true)==new Change("Привет","ghbdtn"),"word capitalization undo");
  Test(DesktopAccess.RevertAfterDelete(reverted,"привет ","приве",false)==null&&
   DesktopAccess.RevertAfterDelete(reverted,"ответ ","ответ",false)==null&&
   DesktopAccess.RevertAfterDelete(null,"a ","a",true)==null,"no unrelated deletion undo");
  Test(DesktopAccess.RevertAfterDelete(reverted,new string('x',89)+"привет ",new string('x',90)+"привет",false)!=null,"sliding deletion");
  Test(!Session.CanRevert(new Change(";sig ","two\nlines "))&&!Session.CanRevert(new Change("a ","b!")),"skip multiline or changed delimiter");
  Test(DesktopAccess.Capitalized("ghbd","Ghbdtn ")==4&&DesktopAccess.Capitalized("ghbd","Gxxdtn ")==null,"Word merged capitalization");
  var emptyProfile=new Profile{DesktopApps=63};
  Test(DesktopAccess.Permissions(emptyProfile)==31,"universal explicit opt in");
  emptyProfile.DesktopApps=0;emptyProfile.UniversalEditors=true;
  Test(DesktopAccess.Permissions(emptyProfile)==32,"universal independent");
  const string host="WindowsForms10.Window.8.app.123";
  Test(!DesktopApi.GenericHost("Demo.exe",host,null)&&DesktopApi.GenericHost("Demo.exe",host,Array.Empty<string>()),"universal host");
  Test(!DesktopApi.GenericHost("Demo.exe",host,new[]{"DEMO.EXE"})&&!DesktopApi.GenericHost("ordinary.exe","Other",Array.Empty<string>()),"excluded host");
  Test(new[]{"Note.exe","Pad.exe","RUENIT.exe","Telegram.exe","Discord.exe","Chrome.exe","Winword.exe","Notepad.exe","KeePass.exe"}
   .All(x=>!DesktopApi.GenericHost(x,host,Array.Empty<string>())),"no universal bypass");
  Test(new Profile().DesktopApps==0&&!new Profile().ExternalSound,"external apps opt in");
  Test(!DesktopAccess.Names(0).Any()&&DesktopAccess.Names(31).Count()==5&&
   DesktopAccess.Names(DesktopApi.Word).Single()=="Word","external permissions independent");
  Test(DesktopAccess.Added("prefix","prefixab")=="ab"&&DesktopAccess.Added("old","other")==null,"bounded insertion");
  Test(DesktopAccess.Added("a","averylongpaste")==null,"skip paste");
  Test(DesktopAccess.Added(new string('a',96),new string('a',95)+"b")=="b","sliding input");
  Test(!DesktopApi.Printable("send\n")&&!DesktopApi.Printable("send\t")&&DesktopApi.Printable("привет "),"no control characters");
  var bounds=new System.Windows.Rect(0,0,1000,800);
  var bottom=new System.Windows.Rect(260,700,600,50);
  var top=new System.Windows.Rect(260,30,600,50);
  bool Edit(int app,string platform,string cls,System.Windows.Rect area)=>DeskField.Recognized(app,System.Windows.Automation.ControlType.Edit,platform,cls,area,bounds);
  Test(Edit(32,"WPF","TextBox",top)&&Edit(32,"WinForm","WindowsForms10.Edit.app.123",top),"desktop text boxes");
  Test(!Edit(32,"WPF","PasswordBox",top)&&!Edit(32,"WinForm","MaskedTextBox",top)&&!Edit(32,"Chrome","TextBox",top),"unsupported controls");
  Test(Edit(1,"Qt","class Ui::InputField::Inner",bottom)&&!Edit(1,"Qt","class Ui::InputField::Inner",top),"telegram compose only");
  Test(Edit(2,"Chrome","slateTextArea_example",bottom)&&!Edit(2,"Chrome","search",bottom),"discord compose only");
  Test(!Edit(4,"Chrome","OmniboxViewViews",top)&&!Edit(4,"Win32","Edit",top),"chrome address excluded");
  Test(!Edit(8,"Win32","NetUITextbox",top)&&!Edit(16,"Win32","SearchBox",top),"exclude office and notepad toolbars");
  var rows=JsonNode.Parse(File.ReadAllText("tests/sample.json")).AsArray();
  int total=0,right=0;lines.Add("dictionary "+engine.Count);
  foreach(bool hold in new[]{false,true})for(int g=0;g<3;g++){
   int correct=0,count=0,attempt=0,wrong=0;
   foreach(var row in rows.Where(r=>(bool)r["hold"]==hold&&(int)r["group"]==g)){
    string input=(string)row["input"],output=Apply(input,new());
    count++;if(output!=input){attempt++;if(output==(string)row["expected"])correct++;else wrong++;}
   }
   lines.Add($"hold={hold} group={g} correct={correct} attempts={attempt} cases={count} missed={(g==2?0:count-attempt)} wrong={wrong}");
   if(hold){total+=attempt;right+=correct;Test(g==2?attempt==0:correct>=count*(g==0?.9:.7),"quality "+g);}
  }
  Test(total>0&&right>=.95*total,"precision "+right+"/"+total);
  double[] times=new double[3000];
  for(int j=-1000;j<times.Length;j++){
   var s=(string)rows[Math.Abs(j)%300]["input"];var start=Stopwatch.GetTimestamp();
   Apply(s,profile);if(j>=0)times[j]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
  }
  Array.Sort(times);lines.Add($"median={times[1500]} p95={times[2850]} ms");Test(times[2850]<20,"budget");
  File.WriteAllLines("artifacts/core.txt",lines);return bad;
 }
}
