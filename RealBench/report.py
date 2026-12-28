"""Write a standalone aggregate report and CSV without corpus excerpts."""
from pathlib import Path
from html import escape as esc
import csv, json
from freeze import base,sha
res=json.loads((base/'results.json').read_bytes())
overlap=json.loads((base/'overlap.json').read_bytes())
t,p,d=res['totals'],res['paired'],res['details']
main=['RUSpellRU','MultidomainGold','GitHubTypoCorpusRu','RU','TOEFL-Spell','GTC-EN']
corpora=[x for x in main if x!='RU']
titles={'RU':'Русский вместе','GTC-EN':'GitHub Typo Corpus EN','TOEFL-Spell/M':'TOEFL-Spell, тип M'}
def title(g):return titles.get(g,g.replace('MultidomainGold/','').replace('/unique',''))
def fmt(n):return f'{n:,}'.replace(',',' ')
def pct(n,k,f=2):return f'{100*n/k:.{f}f}%'.replace('.',',') if k else 'н/д'
def rate(n,k):return f'{1000*n/k:.2f}'.replace('.',',') if k else 'н/д'
def htmltable(header,rows):
    return '<div class="scroll"><table><thead><tr>'+''.join('<th>'+esc(str(x))+'</th>' for x in header)+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+esc(str(x))+'</td>' for x in row)+'</tr>' for row in rows)+'</tbody></table></div>'
def both(g):return t[g+'/080'],t[g+'/090']
def versions(g):
    return zip(['0.8.0','0.9.0'],both(g))
def summary(groups):
    return htmltable(['Выборка','Версия','Записей','Правок в эталоне','Попаданий','Пропусков','Лишних','Полнота','Точность'],
        ([title(g),version,fmt(z['rows']),fmt(z['errors']),fmt(z['hits']),fmt(z['errors']-z['hits']),fmt(z['wrong']),pct(z['hits'],z['errors']),pct(z['hits'],z['actions'])] for g in groups for version,z in versions(g)))
def bykind(g):
    names={'missing':'Пропуск буквы','extra':'Лишняя буква','transpose':'Перестановка','substitute':'Замена буквы','two':'Две операции','3+':'Три и более','case':'Только регистр','yo':'Е или ё, возможна смена регистра','span':'Несколько слов, вставка или удаление','other':'Остальные замены','letter':'Замены одного слова без чистой смены регистра и е/ё','short':'Из них ответ до 4 букв','inTrain':'Пара встречалась при обучении','novel':'Пары не было в файле обучения'}
    rows=[]
    for k,label in names.items():
        z=d[g].get(k)
        if z:
            rows.append([label,fmt(z['n']),fmt(z['080']),fmt(z['090']),pct(z['080'],z['n']),pct(z['090'],z['n']),fmt(z['gain']),fmt(z['loss'])])
    return '<details><summary>'+title(g)+'</summary>'+htmltable(['Тип','Всего','0.8.0','0.9.0','Доля 0.8','Доля 0.9','Выигрыш','Потеря'],rows)+'</details>'

n=sum(t[g+'/080']['rows'] for g in corpora)
diff=sum(p[g]['anyOutput'] for g in corpora)
with (base/'results.csv').open('w',encoding='utf-8-sig',newline='') as f:
    fields=list(t['RU/080'])
    w=csv.writer(f,delimiter=';')
    w.writerow(['group','version',*fields,'recall_pct','precision_pct','extra_per_1k_reference_words'])
    for g in sorted(p):
        for v,z in versions(g):w.writerow([g,v,*[z[k] for k in fields],pct(z['hits'],z['errors'],5),pct(z['hits'],z['actions'],5),rate(z['cleanEdits'],z['cleanWords'])])
page=['''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>RUENIT | Проверка на реальных ошибках</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f4f6f7;color:#15253a;font:16px/1.5 "Segoe UI",sans-serif;font-variant-numeric:tabular-nums}
main{width:min(1180px,96%);margin:30px auto 70px;background:white;border:1px solid #dfe6ed;border-radius:20px;overflow:hidden}
header{background:#122c41;color:white;padding:34px 4% 29px}header b{color:#7fe3cd;font-size:14px;letter-spacing:1.7px}h1{font-size:clamp(26px,4vw,40px);margin:12px 0 8px;line-height:1.2}
p{max-width:96ch;margin:10px 0 18px}header p{color:#d7e3ed}section{padding:8px 4% 12px}h2{font-size:24px;line-height:1.25;margin:1.2em 0 .45em}
.scroll{overflow:auto;margin:12px 0 18px}table{width:100%;border-spacing:0;border-bottom:1px solid #ccd7e0;text-align:right;font-size:14px}
th,td{padding:9px 10px;white-space:nowrap}th{background:#e8eff4;color:#344a5f;font-size:13px;font-weight:600}td{border-top:1px solid #e8eff4}
tr:nth-child(even){background:#f4f8fa}td:first-child,th:first-child{text-align:left;font-weight:600}summary{cursor:pointer;color:#0b635c;padding:12px 0;font-weight:600}details{border-top:1px solid #dfe6ed}
a{color:#0a655f}code{overflow-wrap:anywhere}footer{padding:26px 4%;background:#edf3f6;font-size:14px}
@media print{main{margin:0;width:100%;border:none}th,td{font-size:9px;padding:4px}h2{break-after:avoid}.scroll{overflow:visible}tr{break-inside:avoid}}
</style><main><header><b>RUENIT &nbsp; / &nbsp; 0.8.0 И 0.9.0</b><h1>Проверка на реальных ошибках</h1>''',
f'<p>В {fmt(n)} записях ответы двух версий различались {fmt(diff)} раз ({pct(diff,n,3)}). В каждом случае обе версии получали один и тот же исходный текст.</p></header>',
'<section><h2>Что показала проверка</h2><p>В русских текстах версия 0.9.0 добавила две верные правки и одну лишнюю. На английском в GitHub она дала на 29 верных и на 33 лишние правки больше. На отдельных ошибках TOEFL обе версии ответили одинаково. Ни в одном из пяти основных наборов не достигнуты ориентиры проекта в 70% полноты и 95% точности.</p><h2>Сколько правок совпало с эталоном</h2><p>Полнота показывает долю исправленных ошибок. Точность показывает долю верных правок среди всех сделанных программой. Неверная замена входит и в пропуски, и в лишние правки. Отдельные строки таблицы описывают разные задачи.</p>',summary(main),
'<p>В русскую сумму вошли три предыдущие выборки. В английском TOEFL-Spell доступны изолированные фрагменты эссе. GitHub содержит контекст, включая технические обозначения. Метка опечатки в английском GitHub присвоена автоматически. Общий процент смешал бы разные условия.</p></section>',
'<section><h2>Что изменилось с 0.8.0</h2><p>Выигрыш означает точное исправление, которое удалось только 0.9.0. Потеря означает исправление, которое удалось только 0.8.0. Отдельно показаны новые и исчезнувшие несовпадения с эталоном.</p>',
htmltable(['Выборка','Разных ответов','Выигрыш','Потеря','Итог верных','Новых лишних','Лишних убрано'],
([title(g),fmt(p[g]['anyOutput']),fmt(p[g]['gained']),fmt(p[g]['lost']),f"{p[g]['gained']-p[g]['lost']:+d}",fmt(p[g]['newWrong']),fmt(p[g]['avoidedWrong'])] for g in main)),
'<h2>Контроль на исправленных записях</h2><p>Для каждого эталона начат новый ввод. Считаем словесные правки по отношению к опубликованному варианту. Эталон отдельной опечатки в техническом тексте не гарантирует, что остальная строка идеальна.</p>',
htmltable(['Выборка','Версия','Затронуто записей','Доля','Правок','Слов в эталонах','На 1000 слов'],
([title(g),v,fmt(z['cleanChanged']),pct(z['cleanChanged'],z['rows']),fmt(z['cleanEdits']),fmt(z['cleanWords']),rate(z['cleanEdits'],z['cleanWords'])] for g in main for v,z in versions(g))),'</section>']
page.extend(['<section><h2>Как меняется результат по типу ошибки</h2><p>Классификация по минимальному числу операций с буквами. Это характеристика пары слов. Реальных нажатий в корпусах нет. Для определения типа приводим к нижнему регистру и считаем е и ё одинаковыми. Для зачёта требуется точное совпадение. Строки о буквенных заменах, коротких словах и обучении показывают отдельные срезы.</p>',
    *[bykind(g) for g in ['RU','TOEFL-Spell','GTC-EN','RUSpellRU','MultidomainGold','GitHubTypoCorpusRu']],
    '</section><section><h2>Проверки результата</h2><details><summary>Полное восстановление записей</summary><p>Среди записей с отличиями по словам проверяем совпадение всех слов. В последних столбцах учитываем и пунктуацию, и пробелы среди всех буквально различающихся пар.</p>',
    htmltable(['Выборка','Версия','С отличиями','Восстановлено','Доля','Буквально различны','Полное совпадение'],
    ([title(g),v,fmt(z['affected']),fmt(z['recovered']),pct(z['recovered'],z['affected']),fmt(z['literalNeed']),fmt(z['literalOK'])] for g in main for v,z in versions(g))),
    '</details><details><summary>Без повторов исходной пары</summary>',summary([g+'/unique' for g in corpora]),'</details>',
    '<details><summary>Разделы MultidomainGold и стандартная часть TOEFL-Spell</summary>',summary([g for g in sorted(p) if g.startswith('MultidomainGold/') and not g.endswith('unique')]+['TOEFL-Spell/M']),'</details>',
    '<details><summary>Совпадения с данными обучения</summary>',
    f"<p>Сопоставили полные строки в нижнем регистре с нормализацией пробелов с {fmt(overlap['n'])} записями Tatoeba, OASST1 и Universal Dependencies. Тексты могли учитываться в обучении частично или отбрасываться. Последние колонки показывают замены одного слова с разными буквами, не встречавшиеся парой в файле обучения бустинга. Это проверка конкретных пересечений, она не исключает совпадений частей предложений или отдельных слов.</p>",
    htmltable(['Выборка','Совпало исходных','Из них с правками','Совпало эталонов','Новых пар по случаям','Полнота 0.8','Полнота 0.9'],
              ([title(g),fmt(overlap['counts'][g]['raw']),fmt(overlap['counts'][g]['changedRaw']),fmt(overlap['counts'][g]['target']),fmt(u['n']),pct(u['080'],u['n']),pct(u['090'],u['n'])] for g in corpora for u in [d[g]['novel']])),
    '</details></section>'])
if (base/'sensitivity.json').exists():
    sensitivity=json.loads((base/'sensitivity.json').read_bytes())
    page.extend(['<section><h2>Дополнительная проверка без регистра и е/ё</h2><p>Этот разбор добавлен после получения основных результатов. На русском 985 из 1648 правок в контрольном вводе затрагивали только регистр. Здесь к нижнему регистру и е вместо ё приведены исходник, эталон и уже сохранённые ответы обеих версий. Слова и интервалы сопоставлены заново. Исходные оценки остаются в первой таблице.</p>',
        htmltable(['Выборка','Версия','Эталонных правок','Совпало','Полнота','Точность','Правок в контроле'],
        ([title(g),version,fmt(z['errors']),fmt(z['hits']),pct(z['hits'],z['errors']),pct(z['hits'],z['actions']),fmt(z['cleanEdits'])] for g in main for tag,version in [('080','0.8.0'),('090','0.9.0')] for z in [sensitivity[g+'/'+tag]])),'</section>'])
if (base/'resources.json').exists():
    speed=json.loads((base/'resources.json').read_bytes())
    page.extend(['<section><h2>Нагрузка стенда</h2><p>По пять параллельных потоков в консольном процессе без интерфейса. Эти замеры не показывают задержку отдельной клавиши и загрузку процессора в обычном режиме.</p>',
       htmltable(['Ввод','Версия','Записей','Время, с','Процессорное время, с','Пик ОЗУ, МиБ'],
         ([('Исходные' if s['input']=='source' else 'Эталоны'),s['version'],fmt(s['records']),round(s['seconds'],2),round(s['cpuSeconds'],2),round(s['peakBytes']/2**20,2)] for s in speed)),'</section>'])
page.append('''<footer><b>Метод и ограничения</b>
<p>Проверены Core.dll и данные из архивов x64. Стандартные настройки, по одному символу с виртуальным шагом 100 мс, служебный пробел в конце. У каждой записи отдельная сессия. Подсказки F7 не принимались. У коротких записей мало предшествующего контекста. По этому тесту нельзя судить о пользе памяти в длинном документе.</p>
<p>Учитываются словесные правки с точными границами и содержанием, включая регистр и ё. Интервалы определяются независимым выравниванием по минимальному числу операций над словами. Пунктуация не входит в основной подсчёт. Это собственный способ сравнения двух версий, не официальный рейтинг корпусов. Расхождение с единственным эталоном может быть допустимым вариантом.</p>
<p>Данные предоставили <a href="https://huggingface.co/datasets/ai-forever/spellcheck_benchmark">ai-forever, Russian Spellcheck Benchmark</a> · <a href="https://github.com/EducationalTestingService/TOEFL-Spell">ETS, TOEFL-Spell</a> · <a href="https://github.com/mhagiwara/github-typo-corpus">Hagiwara и Mita, GitHub Typo Corpus</a>.</p>'''+
'<p>SHA-256 файла frozen.json с хешами плана, сборок и входных данных<br><code>'+res['protocol']+'</code></p></footer></main></html>')
(base/'report.html').write_bytes('\n'.join(page).encode('utf-8'))
