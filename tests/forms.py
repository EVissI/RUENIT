"""Build regular paradigms from paired attested forms. CC BY-SA 4.0."""
from pathlib import Path
terms = {}
for lang in ("ru","en"):
    for row in Path(f"data/{lang}.txt").read_text(encoding="utf8").splitlines():
        w,n = row.split()
        if w.isalpha(): terms[w]=int(n)
extra = {}
def add(w,n):
    if w not in terms:
        extra[w]=max(extra.get(w,0),n)
def paradigm(base,second,endings):
    for w,n in terms.items():
        if len(w)<len(base)+4 or not w.endswith(base): continue
        stem=w[:-len(base)]
        other=stem+second
        if other in terms:
            for ending in endings.split():
                add(stem+ending,min(n,terms[other])//3)
paradigm("ать","ает","аю аешь аем аете ают ал ала али ало ай айте")
paradigm("ять","яет","яю яешь яем яете яют ял яла яли яло яй яйте")
paradigm("ить","ишь","ит им ите ил ила или ило")
paradigm("ение","ения","ению ением ении ений ениям ениями ениях")
paradigm("ание","ания","анию анием ании аний аниям аниями аниях")
paradigm("ция","ции","цию цией ций циям циями циях")
paradigm("ость","ости","остью остей остям остями остях")
paradigm("ный","ная","ную ного ной ному ным ные ных ными ное ном")
paradigm("ied","ies","y")
paradigm("ies","ied","ying")
for w,n in terms.items():
    if not w.endswith("ing") or len(w)<7: continue
    root=w[:-3]
    if root+"ed" not in terms: continue
    if root+"e" in terms: root+="e"
    elif root[-1]==root[-2] and root[:-1] in terms: root=root[:-1]
    if root in terms and not root.endswith("y"):
        add(root+("es" if root.endswith(("s","x","ch","sh","z","o")) else "s"),n//3)
for stem in "исправля проверя изменя заменя добавля обновля удаля вставля ускоря замедля повторя отправля оставля представля определя объясня сохраня выделя применя включа выключа печата работа чита набира нажима показыва обрабатыва".split():
    for ending in "ть ю ешь ет ем ете ют л ла ло ли й йте".split():
        add(stem+ending,18000 if ending=="ет" else 900)
for stem in "correct autocorrect type retype debug install update delete save test check fix switch compare replace configure generate create process restart download upload paste change customize detect protect enable disable synchronize scroll suggest edit".split():
    add(stem,1800)
    add(stem+("es" if stem.endswith(("s","x","ch")) else "s"),900)
    add(stem.removesuffix("e")+("ged" if stem=="debug" else "ed"),900)
    add(stem.removesuffix("e")+("ging" if stem=="debug" else "ing"),900)
for w in """программирование программирования программист программиста программисты программистов хеллоу хай хей прив норм нормас окей пжлст ща збс пасиб хз чел блин блинчик залип залипла описка описки опиской описку приёмка приёмке приёмки приёмкой приёмку приемка приемке приемки приемкой приемку
автозамене автозаменой автозамен автоисправлении автоисправлениями опечаткам опечаткой отладка отладки отладку отладке отладчик
сетевой сетевые сетевого сетевом приложение приложению тестим тестить тестируешь тестируем баг баги багов багнутый багнуто
плагин плагины плагина плагинов плагином маскоту курсор курсора файлик вайфай браузер браузера браузере скриншот скрин
интерфейс интерфейсе интерфейса сборка сборку сборке сборки словоформа словоформ словоформы словарный программист
хост скрипт скрипты исходники проектом исходниках кириллица латиница юникод эмодзи гитхаб пайтон питон кодекс
workspace notebook desktop desktopapp debugging testing parser parsers token tokens benchmark screenshot plugin plugins coding
markdown config uninstall reddit gmail visual autocomplete typo misspelling misspellings recognition dictionary macbook
wifi chatgpt chat chatbot emojis emoji laptop kotlin flask django minecraft steam roblox twitch opera unity padding
workstation metadata javascript typescript terminal runtime keyboard shortcut shortcuts placeholder scroll tooltip clipboard
paste reboot login logout signup password sandbox server client startup script scripts github developer build branch repository
данил данила арсен ксения владлена никита василиса николь евгения алексей дмитрий егор тимур артём артем виктория владислав анастасия вероника константин максим андреевна android ios css http npm npx node docker sudo bash powershell gmail outlook yandex skype zoom youtube whatsapp tiktok instagram vscode vpn ssh faq cpu gpu usb ftp tcp localhost nginx curl make cd mkdir rmdir ls pip pytest nodejs printf scanf admin root test dev demo null true false github gitlab rust go kotlin mysql sqlite firefox chrome blender excel фекалии фекалиям фекалий фекалиями фекалиях какашку какашки какашка какашек какашках какашкой какашечка какашечки покакал покакала покакать говнюшка экскрементах пофиг ахаха ахах хаха хахаха лол щас спс пж мб ок че чё блин чел лан имхо кста спасибки опечатка опечатки опечаток опечатками опечатках опечатку опечатке опечаткой автозамена автозамену автозамены автоисправление автоисправления автоисправлений автоисправлением раскладка раскладку раскладке раскладки раскладкой клавиатура клавиатуре клавиатуры клавиатуру клавиатурой приложение приложения приложении приложениями приложениях маскот маскота маскотом зайчик зайчика зайчику зайчиком зайчике словарь словаря словаре словарём словарем словари словарей словарях настройка настройках настройки настройку настроек тестовом текстовое текстовом проверка проверки проверку печатается печатать реально работает пожалуйста спасибо здравствуйте извините добро пожаловать руенит ruenit codex github openai git npm python dotnet linux windows macos username localhost https http www json html yaml sql api url pdf xml lol haha lmao idk btw omg discord telegram keyboard keyboards typo typos autocomplete autocorrection spelling mistakes corrections dictionary dictionaries layout layouts application applications software programming developer message messages tomorrow beautiful necessary definitely receive separate because example examples poopy poop pooping pooped feces faeces""".split():
    add(w,1200)
Path("data/forms.txt").write_bytes("".join(f"{w} {n}\n" for w,n in sorted(extra.items())).encode())
print(len(extra))

