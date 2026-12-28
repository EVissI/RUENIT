"""Small regular inflection classes for desktop vocabulary."""
from pathlib import Path
forms={}
def generate(stems,endings,weight):
    for stem in stems.split():
        for end in endings.split():
            forms[stem+end.replace("_","")]=weight
generate("проверя исправля отправля обновля печата чита набира нажима открыва закрыва заменя сохраня изуча выбира меня запуска работа обсужда принима получа начина заканчива забыва вспомина покупа гуля слуша игра встреча дума мечта жела ожида отвеча реша добавля удаля ","ю ешь ет ем ете ют ть л ла ло ли й йте ющий ющая ющие ющего ющую ющему ющих я",550)
generate("тестир программир копир анализир редактир импортир экспортир планир путешеств","ую уешь ует уем уете уют овать овал овала овало овали уй уйте ующий ующая ующие ующего ующую ующему ующих уя",550)
generate("словосочетани предложени исправлени изменени приложени сообщени обновлени сохранени расширени уведомлени разрешени исключени упражнени выражени сочетани окончани спряжени склонени приглашени изображени сравнени заявлени настроени описани состояни","е я ю ем и й ям ями ях",420)
generate("документ текст курсор редактор монитор проект компьютер ноутбук телефон алгоритм сервер процесс принтер планшет смартфон вариант символ пробел перевод ответ вопрос урок пример","_ а у ом е ы ов ам ами ах",350)
for root in ("ноутбук","урок"):
    forms.pop(root+"ы")
    forms[root+"и"]=350
generate("правильн обычн удобн важн нужн понятн дополнительн доступн интересн любим сильн красив полезн локальн системн грамотн сложн активн понятн программн прекрасн отдельн","ый ая ое ые ого ой ому ым ом ую ых ыми",380)
generate("приложени исправлени переключени восстановлени исправлени завершени подключени отключени заявлени поздравлени","е ю я ем и ям ями й ях",400)
generate("проверя исправля обновля открыва закрыва запуска сохраня заменя добавля удаля меня отправля","ется ются лся лась лись лось ться",420)
generate("programmer computer keyboard desktop smartphone document printer monitor browser sentence letter character word message mistake typo project application algorithm friend morning evening meeting appointment order student teacher question answer invitation suggestion system method solution file folder number","_ s",400)
generate("correct check work start install confirm open download upload print restart learn explain walk visit play enjoy help follow test ask call talk look suggest answer enter connect return select click respond","_ s ed ing",500)
generate("typ sav chang receiv mov updat includ continu lik clos invit replac creat complet arriv delet","e es ed ing",500)
generate("write writes wrote written writing","_",500)
generate("stop plan drop submit prefer begin run","_",500)
for base,double in [("stop","stopp"),("plan","plann"),("drop","dropp"),("submit","submitt"),("prefer","preferr")]:
    generate(double,"ing ed",500)
generate("stud tr cr repl carr appl","y ies ied ying",500)
Path("data/morph.txt").write_bytes("".join(f"{w} {n}\n" for w,n in sorted(forms.items())).encode())
