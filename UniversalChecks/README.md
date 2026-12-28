# Стенд WinForms и WPF

Стенд запускает отдельный Fields.exe дважды. Один процесс содержит стандартную форму Windows Forms, другой окно WPF. Fields не ссылается на RUENIT. Runner загружает собранные Core.dll и RUENIT.dll. На время каждого теста адаптер ограничен конкретным дочерним процессом, доступ к другим программам не предоставляется. Для допуска поля нужны те же проверки, что в обычном режиме.

Запускайте под обычным пользователем Windows x64 на выделенном рабочем столе с раскладками RU и EN и доступным выходом звука. Во время синтетического ввода оставьте фокус тестовым окнам. Используйте локально собранный Fields.exe из этого проекта. Тестовые программы работают с пустыми полями. Ввод в парольные поля отсутствует.

После сборки продукта с помощью build.ps1 из корня проекта в PowerShell выполните команды ниже. Для SDK в другом каталоге замените путь .sdk. Для проверки распакованного ZIP передайте сборке Runner параметр -p:ProductDir с абсолютным путём к каталогу RUENIT.exe.

```powershell
$env:DOTNET_ROOT = "$PWD\.sdk"
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
./.sdk/dotnet.exe build UniversalChecks/Fields -c Release --configfile NuGet.Config
./.sdk/dotnet.exe build UniversalChecks/Runner -c Release --configfile NuGet.Config
./.sdk/dotnet.exe UniversalChecks/Runner/bin/Release/net10.0-windows/IntegrationChecks.dll UniversalChecks/Fields/bin/Release/net10.0-windows/Fields.exe
```

Успешный прогон заканчивается кодом 0 и строкой failures=0. В каждой программе проверяются режим по умолчанию, исключение, исправление раскладки в TextBox, подсказка и Tab в многострочном поле, опечатка в RichTextBox, Backspace и F8, видимость персонажа и активность микшера. Проверяются запреты для выделения, пароля, поля только для чтения и кнопки. В конце программа исключается при активном поле, снова допускается, затем проверяются пауза и отзыв разрешения.
