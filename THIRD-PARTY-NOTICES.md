# RUENIT 0.21.1

Собственный код RUENIT распространяется по лицензии MIT. Copyright (c) 2026 EVissI. Полный текст в [LICENSE](LICENSE).

Иллюстрация на вкладке «Проверка» и значок по образцу владельца опубликованы в составе RUENIT с его разрешения. Лицензия на код не распространяется на графику, данные, обученные модели и сторонние компоненты. Условия для них приведены отдельно ниже.

## 0.12.0

В 0.12.0 short.bin содержит индекс словаря lex.bin для поиска двух пропущенных букв. Числовые модели union.bin и decision.bin обучены с LightGBM 4.6.0 на ранее подготовленных материалах выпусков 0.8.0 и 0.10.0 с дополнительной имитацией опечаток. Происхождение данных и условия соответствующих наборов указаны ниже. Условия для добавленных таблиц весов совпадают с условиями для моделей 0.11.0. Стенд с отложенными примерами и тексты контрольных корпусов не входят в приложение.

В 0.11.0 добавлены числовые модели style0.bin - style4.bin и policy.bin. В них закодированы решения деревьев на основе частот, типов слов и контекстных признаков. Исходные текстовые корпуса в комплект не входят. Добавленные таблицы весов распространяются на условиях CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/ . Использованы LightGBM, UD English EWT, UD Russian GSD и материалы ai-forever, описанные ниже. Новые выборки включают MultidomainGold, GitHubTypoCorpusRu и RUSpellRU из того же Russian Spellcheck Benchmark, а также следующие материалы.

- Hagiwara и Mita, GitHub Typo Corpus, https://github.com/mhagiwara/github-typo-corpus . Для анализа решений использованы агрегированные признаки отредактированных строк. Права на исходные материалы остаются у их авторов.
- Flor, Fried и Rozovskaya, Educational Testing Service, TOEFL-Spell, https://github.com/EducationalTestingService/TOEFL-Spell/tree/252ee893b75dbf6186facf9ffda5fc4bc5dc9eca . CC BY-SA 4.0. Веса рассчитаны по обезличенным числовым признакам и совпадениям с разметкой.

## 0.10.0

В 0.10.0 добавлен data/near.bin, производный индекс словаря lex.bin на тех же условиях CC BY-SA 4.0. Модели data/natural.bin и data/confidence.bin и числовая таблица data/errors.bin используют данные, перечисленные ниже, и источники бустинга 0.8.0. Адаптации таблиц и весов доступны по CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/ . Сборка индекса и моделей описана в Train/README.md. В программу не включены LightGBM, Python и обучающие тексты.

- Данные об английских ошибках взяты из словаря проекта Codespell, производного от английской Википедии. Использован только словарь, https://github.com/codespell-project/codespell/blob/0ccc3d5ffa8ff257b1d5244b6d8c7108d2aca93c/codespell_lib/data/dictionary.txt . Участники Codespell и Wikipedia, CC BY-SA 3.0, https://creativecommons.org/licenses/by-sa/3.0/ . Выбраны однозначные пары, рассчитаны числовые признаки и веса.
- Данные об ошибках в русском тексте взяты из RUSpellRU, ai-forever, Russian Spellcheck Benchmark, https://huggingface.co/datasets/ai-forever/spellcheck_benchmark/tree/3395aa540689e4393c3e18d063e73a5b99d7f047 . Использована часть train с разметкой исходного и исправленного вариантов. Карточка корпуса указывает MIT.
- data/technical.txt составлен из словарей software-terms, coding-terms, computing-acronyms, software-tools и software-services от Street Side Software. Отобраны однословные термины, приведены к нижнему регистру. https://github.com/streetsidesoftware/cspell-dicts/tree/04b42068da706e029e7bb20539ccceace7d5216a/dictionaries/software-terms . Лицензия пакета приведена ниже.

The MIT License (MIT)

Copyright (c) 2017-2025 Street Side Software <support@streetsidesoftware.nl>

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.

В 0.9.0 добавлен data/topics.bin. Для связи словоформ использованы UniMorph RU/EN, OpenCorpora в составе pymorphy3-dicts-ru и Universal Dependencies Russian GSD и English EWT. Связи слов рассчитаны по отфильтрованным фрагментам Tatoeba RU/EN и ответам OpenAssistant OASST1. Лицензии, ссылки и атрибуции приведены ниже, списки авторов Tatoeba находятся в rus-contributors.txt и eng-contributors.txt. Таблица включает только числовые идентификаторы словарных статей, признаки и веса. Редакционные связи дополняют статистику. Исходный код преобразований и список редакционных связей находятся в tests/topics.py и tests/concepts.txt. Производная таблица предоставляется на условиях CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/ .

В 0.8.0 data/boost.bin содержит числовые пороги и веса деревьев. Использованы преобразованные признаки и искусственные опечатки по материалам Universal Dependencies Russian GSD и English EWT, Tatoeba (списки авторов в комплекте), OASST1 (включая отдельную выборку ответов длиной 200-300 слов) и частотных словарей проекта. Указанные ниже ограничения на длину ответов для dialogue.bin и window.bin относятся к этим индексам. Исходные фразы в модель не включены. Модель предоставляется на условиях CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/ . Сжатые индексы pairs.bin, window.bin и dialogue.bin сохраняют источники и лицензии исходных таблиц.

Только при подготовке модели используются LightGBM 4.6.0 (Microsoft, MIT, https://github.com/microsoft/LightGBM), NumPy 2.2.6 (BSD-3-Clause, https://numpy.org) и SciPy 1.15.3 (BSD-3-Clause, https://scipy.org). Эти пакеты не распространяются с приложением или исходным архивом. Платформа обучения и контрольные суммы указаны в Train.


В 0.7.0 добавлен data/pairs.bin. Источник - авторы русских и английских предложений Tatoeba, https://tatoeba.org/en/downloads , лицензия CC BY 2.0 FR https://creativecommons.org/licenses/by/2.0/fr/ . Списки авторов по данным выгрузки находятся в rus-contributors.txt и eng-contributors.txt, в исходном архиве в tests. Файлы rus_sentences и eng_sentences из https://downloads.tatoeba.org/exports/per_language/ преобразованы в таблицу хешей и округлённых частот для единичных слов, пар и троек. Сами предложения не включены. Методика и суммы приведены в исходном архиве в tests/pairs.py.


В 0.6.0 добавлен индекс data/window.bin с преобразованными частотами из Tatoeba CC0 и OpenAssistant OASST1 Apache 2.0. Отфильтрованы те же деревья диалогов, что для dialogue.bin. Индексы data/agreement.bin и data/english.bin содержат хеши, признаки согласования и словоформы в хешированном виде на основе OpenCorpora, английского UniMorph и словарной выборки проекта. Индексы agreement.bin и english.bin распространяются под CC BY-SA 4.0. Источники и лицензии указаны ниже. Скрипты построения входят в исходную поставку.

Данные data/en.txt и data/ru.txt без изменений из FrequencyWords, Hermit Dave, OpenSubtitles 2018. Лицензия данных CC BY-SA 4.0 https://creativecommons.org/licenses/by-sa/4.0/ . Источник https://github.com/hermitdave/FrequencyWords/tree/master/content/2018 . Файлы en/en_50k.txt и ru/ru_50k.txt. При запуске отбираются буквенные токены обоих языков. Производные частотные данные под той же лицензией.
SHA256 en 5351FF405B1126EF555791DD4D9798A48E3E9A501A9FC481A9DA957752CFB458
SHA256 ru 6095F507CC167488EC66ADA5A85AC50433503A08AD24A07C6EABDF54352C4E7F

Microsoft .NET Core и Windows Desktop 10.0.16 x64 из Microsoft SDK 10.0.405. См. runtime/LICENSE.txt и runtime/ThirdPartyNotices.txt. Шрифт Segoe UI системный, не поставляется. Дополнительных NuGet-пакетов нет.
Оригинальные звуки клавиш синтезируются в src/KeyAudio.cs. XAudio2 2.9 загружается из Windows. Вектор создан по предоставленному образцу 01. Чернила и манифест из комплекта владельца. Сторонний код корректоров не переносился.
data/colloquial.txt - собственный дополнительный список разговорных слов RU/EN без частот, составленный для проекта.
В 0.4.0 добавлены производные данные FrequencyWords 2018 Hermit Dave / OpenSubtitles, CC BY-SA 4.0 (ссылка выше). Исходные списки в каталоге content/2018 того же репозитория.
ru/ru_full.txt SHA256 32DFD94138AEA2667EC455DCC8512029E39BD4B8EA70B09410D569B69D511A30
en/en_full.txt SHA256 7FEA67AB954E2C01DF6C608C9826E594CF36F8823B3243554F88245FB75DC506
data/extended.txt и data/reserve.txt получены отбором по алфавиту и частоте с исключением части опечаток (tests/vocabulary.py). data/forms.txt содержит производные словоформы и дополнения проекта с оценочными весами (tests/forms.py). Все три файла распространяются под CC BY-SA 4.0. Сочетания в data/context.txt составлены для проекта.

В версии 0.4.0 data/lex.bin является производным индексом FrequencyWords 2018 и локальных словоформ по CC BY-SA 4.0. Сборка индекса в tests/pack.py включает отбор одноалфавитных слов, расчёт весов, списки удалений и триграмм. data/morph.txt получен из tests/morph.py. data/phrases.txt составлен для проекта. Реализация симметричных удалений написана в Core без стороннего программного кода или пакетов.

## Словоформы и контекст 0.4.0

- data/oc.bin содержит таблицу переходов OpenCorpora, редакция 417150, https://opencorpora.org/ из https://pypi.org/project/pymorphy3-dicts-ru/2.4.417150.4580142/ . Код пакета не включён.
- data/forms.bin и data/corpus.txt используют отобранные формы и признаки OpenCorpora, UniMorph Russian https://github.com/unimorph/rus и UniMorph English https://github.com/unimorph/eng . Источники CC BY-SA 3.0 https://creativecommons.org/licenses/by-sa/3.0/ . Таблица oc.bin под той же лицензией. Объединённые и изменённые формы, веса и поисковый индекс lex.bin распространяются под CC BY-SA 4.0 https://creativecommons.org/licenses/by-sa/4.0/ .
- data/usage.bin содержит частоты пар и троек слов Tatoeba, выгрузки CC0 rus и eng https://tatoeba.org/en/downloads https://creativecommons.org/publicdomain/zero/1.0/ . Частоты также применены при отборе форм.
- data/syntax.bin содержит агрегированные веса переходов между частями речи по разметке Universal Dependencies, UD Russian GSD https://github.com/UniversalDependencies/UD_Russian-GSD и UD English EWT https://github.com/UniversalDependencies/UD_English-EWT . CC BY-SA 4.0 https://creativecommons.org/licenses/by-sa/4.0/ . Исходные предложения не включены.

## Частотная таблица 0.4.1

В версии 0.5.0 обновлён порог отбора сочетаний. data/dialogue.bin содержит преобразованные агрегированные частоты слов и пар слов из OpenAssistant Conversations Dataset (OASST1), OpenAssistant contributors, 2023-04-12. Источник https://huggingface.co/datasets/OpenAssistant/oasst1 по лицензии Apache License 2.0 https://www.apache.org/licenses/LICENSE-2.0 . Текст лицензии приведён ниже. Использованы отфильтрованные ответы RU и EN, без исходных текстов и метаданных в поставке. Диалоги с ответами длиной от 200 до 300 слов исключены.

~~~text

                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

   Copyright [yyyy] [name of copyright owner]

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.

~~~
