using System;
using System.Linq;

namespace MacroPadStudio {
static class ApplicationAssignmentPresets {
 // Eight app-specific keys come first, followed by four common workflow keys
 // and four Windows keys. Regulators use the standard press/CCW/CW order.
 internal static readonly AssignmentPreset[] All={
  // Браузеры
  App("Google Chrome","Браузеры","chrome.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","История"), K("Ctrl+J","Загрузки"), K("Ctrl+D","Добавить закладку"), K("Ctrl+Shift+A","Поиск по вкладкам")),
  App("Microsoft Edge","Браузеры","msedge.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","История"), K("Ctrl+J","Загрузки"), K("Ctrl+D","Добавить в избранное"), K("Ctrl+Shift+S","Снимок веб-страницы")),
  App("Mozilla Firefox","Браузеры","firefox.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","Боковая панель истории"), K("Ctrl+J","Загрузки"), K("Ctrl+B","Боковая панель закладок"), K("F7","Навигация курсором")),
  App("Opera","Браузеры","opera.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","История"), K("Ctrl+J","Загрузки"), K("Ctrl+D","Добавить закладку"), K("Alt+P","Настройки")),
  App("Brave","Браузеры","brave.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","История"), K("Ctrl+J","Загрузки"), K("Ctrl+D","Добавить закладку"), K("Ctrl+Shift+N","Приватное окно")),
  App("Vivaldi","Браузеры","vivaldi.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+T","Вернуть вкладку"),
   K("Ctrl+H","История"), K("Ctrl+J","Загрузки"), K("Ctrl+D","Добавить закладку"), K("F2","Быстрые команды")),

  // Разработка
  App("Visual Studio Code","Разработка","Code.exe",
   K("Ctrl+Shift+P","Палитра команд"), K("Ctrl+P","Открыть файл"), K("Ctrl+Shift+F","Поиск по проекту"), K("Ctrl+B","Боковая панель"),
   K("Ctrl+`","Терминал"), K("F5","Начать или продолжить отладку"), K("F9","Точка останова"), K("Shift+Alt+F","Форматировать документ")),
  App("Visual Studio","Разработка","devenv.exe",
   K("Ctrl+Q","Поиск функций и настроек"), K("Ctrl+T","Перейти к файлу или символу"), K("Ctrl+Shift+F","Поиск в файлах"), K("Ctrl+Shift+B","Собрать решение"),
   K("F5","Запустить отладку"), K("Ctrl+F5","Запуск без отладки"), K("F9","Точка останова"), K("F12","К определению")),
  App("IntelliJ IDEA","Разработка","idea64.exe",
   K("Ctrl+Shift+A","Найти действие"), K("Ctrl+Shift+N","Перейти к файлу"), K("Ctrl+E","Недавние файлы"), K("Ctrl+Shift+F","Поиск по проекту"),
   K("Shift+F10","Запустить"), K("Shift+F9","Отладить"), K("Ctrl+Alt+L","Форматировать код"), K("Alt+Enter","Доступные исправления")),
  App("PyCharm","Разработка","pycharm64.exe",
   K("Ctrl+Shift+A","Найти действие"), K("Ctrl+Shift+N","Перейти к файлу"), K("Ctrl+E","Недавние файлы"), K("Ctrl+Shift+F","Поиск по проекту"),
   K("Shift+F10","Запустить скрипт"), K("Shift+F9","Отладить"), K("Alt+F12","Терминал"), K("Ctrl+Alt+O","Оптимизировать импорты")),
  App("WebStorm","Разработка","webstorm64.exe",
   K("Ctrl+Shift+A","Найти действие"), K("Ctrl+Shift+N","Перейти к файлу"), K("Ctrl+E","Недавние файлы"), K("Ctrl+Shift+F","Поиск по проекту"),
   K("Shift+F10","Запустить конфигурацию"), K("Alt+F12","Терминал"), K("Ctrl+Alt+L","Форматировать код"), K("Ctrl+Alt+Shift+T","Меню рефакторинга")),
  App("Android Studio","Разработка","studio64.exe",
   K("Ctrl+Shift+A","Найти действие"), K("Ctrl+Shift+N","Перейти к файлу"), K("Ctrl+Shift+F","Поиск по проекту"), K("Shift+F10","Запустить приложение"),
   K("Shift+F9","Отладить"), K("Ctrl+F9","Собрать проект"), K("Ctrl+Alt+L","Форматировать код"), K("Alt+Enter","Доступные исправления")),
  App("Notepad++","Разработка","notepad++.exe",
   K("Ctrl+N","Новый документ"), K("Ctrl+O","Открыть"), K("Ctrl+S","Сохранить"), K("Ctrl+Shift+S","Сохранить как"),
   K("Ctrl+H","Заменить"), K("Ctrl+G","Перейти к строке"), K("Ctrl+D","Дублировать строку"), K("Ctrl+Shift+F","Найти в файлах")),
  App("GitHub Desktop","Разработка","GitHubDesktop.exe",
   K("Ctrl+N","Новый репозиторий"), K("Ctrl+O","Добавить локальный репозиторий"), K("Ctrl+Shift+O","Клонировать репозиторий"), K("Ctrl+Shift+N","Новая ветка"),
   K("Ctrl+T","Список репозиториев"), K("Ctrl+B","Список веток"), K("Ctrl+1","Изменения"), K("Ctrl+2","История")),
  App("Windows Terminal","Разработка","WindowsTerminal.exe",
   K("Ctrl+Shift+T","Новая вкладка"), K("Ctrl+Shift+W","Закрыть панель"), K("Ctrl+Shift+F","Найти в терминале"), K("Ctrl+Shift+C","Копировать выделенное"),
   K("Ctrl+Shift+V","Вставить"), K("Ctrl+,","Настройки"), K("Ctrl+Tab","Следующая вкладка"), K("Ctrl+Shift+Tab","Предыдущая вкладка")),

  // Офис и документы
  App("Microsoft Word","Офис и документы","WINWORD.exe",
   K("Ctrl+S","Сохранить"), K("Ctrl+F","Найти"), K("Ctrl+H","Заменить"), K("Ctrl+B","Полужирный"),
   K("Ctrl+I","Курсив"), K("Ctrl+U","Подчеркнуть"), K("Ctrl+E","Выравнять по центру"), K("Ctrl+Enter","Разрыв страницы")),
  App("Microsoft Excel","Офис и документы","EXCEL.exe",
   K("Ctrl+S","Сохранить"), K("Ctrl+F","Найти"), K("F2","Редактировать ячейку"), K("Ctrl+1","Формат ячеек"),
   K("Alt+=","Автосумма"), K("Ctrl+T","Создать таблицу"), K("Ctrl+Shift+L","Фильтры"), K("Ctrl+Semicolon","Текущая дата")),
  App("Microsoft PowerPoint","Офис и документы","POWERPNT.exe",
   K("Ctrl+S","Сохранить"), K("Ctrl+M","Новый слайд"), K("Ctrl+D","Дублировать"), K("Ctrl+G","Сгруппировать"),
   K("Ctrl+Shift+G","Разгруппировать"), K("F5","Показ с начала"), K("Shift+F5","Показ с текущего слайда"), K("Ctrl+K","Вставить ссылку")),
  App("Microsoft Outlook (классический)","Офис и документы","OUTLOOK.exe",
   K("Ctrl+Shift+M","Новое письмо"), K("Ctrl+R","Ответить"), K("Ctrl+Shift+R","Ответить всем"), K("Ctrl+F","Переслать"),
   K("Ctrl+E","Поиск"), K("Ctrl+1","Почта"), K("Ctrl+2","Календарь"), K("Ctrl+Y","Перейти к папке")),
  App("Microsoft OneNote","Офис и документы","ONENOTE.exe",
   K("Ctrl+N","Новая страница"), K("Ctrl+T","Новый раздел"), K("Ctrl+E","Поиск по блокнотам"), K("Ctrl+F","Найти на странице"),
   K("Ctrl+1","Флажок задачи"), K("Ctrl+K","Вставить ссылку"), K("Ctrl+Shift+M","Быстрая заметка"), K("Ctrl+Alt+D","Прикрепить окно сбоку")),
  App("LibreOffice Writer","Офис и документы","soffice.bin",
   K("Ctrl+S","Сохранить"), K("Ctrl+H","Найти и заменить"), K("Ctrl+B","Полужирный"), K("Ctrl+I","Курсив"),
   K("Ctrl+M","Очистить прямое форматирование"), K("F5","Навигатор"), K("Ctrl+Enter","Разрыв страницы"), K("Ctrl+Shift+V","Специальная вставка")),
  App("LibreOffice Calc","Офис и документы","soffice.bin",
   K("Ctrl+S","Сохранить"), K("F2","Редактировать ячейку"), K("Ctrl+1","Формат ячеек"), K("Ctrl+Home","Начало листа"),
   K("Ctrl+End","Последняя заполненная область"), K("Ctrl+D","Заполнить вниз"), K("Ctrl+R","Заполнить вправо"), K("F4","Переключить тип ссылки в формуле")),
  App("Adobe Acrobat Reader","Офис и документы","AcroRd32.exe",
   K("Ctrl+O","Открыть PDF"), K("Ctrl+F","Найти"), K("Ctrl+Shift+F","Расширенный поиск"), K("Ctrl+L","Полноэкранный режим"),
   K("Ctrl+0","Подогнать страницу"), K("Ctrl+1","Фактический размер"), K("Ctrl+2","Подогнать по ширине"), K("Ctrl+P","Печать")),
  App("Notion","Офис и документы","Notion.exe",
   K("Ctrl+P","Поиск страниц"), K("Ctrl+N","Новая страница"), K("Ctrl+Shift+L","Сменить светлую и тёмную тему"), K("Ctrl+K","Добавить ссылку"),
   K("Ctrl+Shift+1","Заголовок 1"), K("Ctrl+Shift+2","Заголовок 2"), K("Ctrl+Shift+4","Задача с флажком"), K("Ctrl+Shift+5","Маркированный список")),

  // Графика и 3D
  App("Adobe Photoshop","Графика и 3D","Photoshop.exe",
   K("V","Перемещение"), K("B","Кисть"), K("E","Ластик"), K("M","Прямоугольное выделение"),
   K("L","Лассо"), K("I","Пипетка"), K("Ctrl+T","Свободное трансформирование"), K("Ctrl+J","Слой через копирование")),
  App("Adobe Illustrator","Графика и 3D","Illustrator.exe",
   K("V","Выделение"), K("A","Прямое выделение"), K("P","Перо"), K("T","Текст"),
   K("M","Прямоугольник"), K("Ctrl+G","Сгруппировать"), K("Ctrl+Shift+G","Разгруппировать"), K("Ctrl+Y","Режим контуров")),
  App("Adobe Lightroom Classic","Графика и 3D","Lightroom.exe",
   K("G","Сетка в библиотеке"), K("E","Одиночное фото"), K("D","Обработка"), K("R","Кадрирование"),
   K("P","Пометить как выбранное"), K("X","Пометить как отклонённое"), K("U","Снять флаг"), K("Ctrl+Shift+E","Экспорт")),
  App("GIMP","Графика и 3D","gimp-3.0.exe",
   K("P","Кисть"), K("Shift+E","Ластик"), K("M","Перемещение"), K("R","Прямоугольное выделение"),
   K("F","Свободное выделение"), K("O","Пипетка"), K("Shift+C","Кадрирование"), K("Ctrl+Shift+E","Экспортировать как")),
  App("Krita","Графика и 3D","krita.exe",
   K("B","Кисть"), K("E","Переключить ластик"), K("T","Переместить"), K("Ctrl+T","Трансформировать"),
   K("Ctrl+J","Дублировать слой"), K("Tab","Только холст"), K("M","Зеркально отразить холст"), K("Ctrl+Shift+A","Снять выделение")),
  App("Inkscape","Графика и 3D","inkscape.exe",
   K("S","Выделение"), K("N","Узлы"), K("B","Кривые Безье"), K("R","Прямоугольник"),
   K("E","Эллипс"), K("T","Текст"), K("Ctrl+G","Сгруппировать"), K("Ctrl+Shift+G","Разгруппировать")),
  App("Figma Design","Графика и 3D","Figma.exe",
   K("V","Перемещение"), K("F","Фрейм"), K("R","Прямоугольник"), K("P","Перо"),
   K("T","Текст"), K("Shift+A","Автоматическая компоновка"), K("Ctrl+G","Сгруппировать"), K("Ctrl+D","Дублировать")),
  App("Affinity Photo","Графика и 3D","Photo.exe",
   K("V","Перемещение"), K("B","Кисть"), K("E","Ластик"), K("C","Кадрирование"),
   K("M","Инструмент выделения"), K("T","Инструмент текста"), K("Ctrl+J","Дублировать"), K("Ctrl+Shift+Alt+S","Экспорт")),

  // Видео и звук
  App("Adobe Premiere Pro","Видео и звук","Adobe Premiere Pro.exe",
   K("V","Выделение"), K("C","Лезвие"), K("I","Точка входа"), K("O","Точка выхода"),
   K("Ctrl+K","Разрез на позиции воспроизведения"), K("Q","Обрезать до курсора с удалением просвета"), K("W","Обрезать после курсора с удалением просвета"), K("Ctrl+M","Экспорт медиа")),
  App("Adobe After Effects","Видео и звук","AfterFX.exe",
   K("V","Выделение"), K("H","Прокрутка вида"), K("P","Позиция слоя"), K("S","Масштаб слоя"),
   K("R","Вращение слоя"), K("T","Непрозрачность слоя"), K("U","Показать ключевые кадры"), K("Ctrl+Shift+D","Разделить слой")),
  App("DaVinci Resolve","Видео и звук","Resolve.exe",
   K("A","Выделение"), K("B","Лезвие"), K("T","Режим подрезки"), K("I","Точка входа"),
   K("O","Точка выхода"), K("J","Обратное воспроизведение"), K("K","Остановить"), K("L","Воспроизведение вперёд")),
  App("CapCut Desktop","Видео и звук","CapCut.exe",
   K("Ctrl+B","Разделить клип"), K("Ctrl+Z","Отменить"), K("Ctrl+Shift+Z","Повторить"), K("Ctrl+C","Копировать"),
   K("Ctrl+V","Вставить"), K("Left","Назад на кадр"), K("Right","Вперёд на кадр"), K("Ctrl+E","Экспорт")),
  App("OBS Studio","Видео и звук","obs64.exe",
   K("Ctrl+Z","Отменить редактирование сцены"), K("Ctrl+Shift+Z","Повторить редактирование сцены"), K("Ctrl+C","Копировать источник"), K("Ctrl+V","Вставить ссылку на источник"),
   K("Ctrl+D","Сбросить трансформацию"), K("Ctrl+F","Вписать источник в экран"), K("Ctrl+S","Растянуть источник на экран"), K("Ctrl+E","Редактировать трансформацию")),
  App("Audacity","Видео и звук","audacity.exe",
   K("R","Начать запись"), K("P","Пауза"), K("Ctrl+I","Разделить клип"), K("Ctrl+J","Соединить клипы"),
   K("Ctrl+E","Приблизить выделение"), K("Ctrl+F","Показать весь проект"), K("Ctrl+1","Увеличить масштаб"), K("Ctrl+3","Уменьшить масштаб")),
  App("REAPER","Видео и звук","reaper.exe",
   K("Ctrl+L","Переключить повтор"), K("Ctrl+R","Начать запись"), K("S","Разрезать элементы"), K("M","Добавить маркер"),
   K("Ctrl+T","Добавить дорожку"), K("Ctrl+S","Сохранить проект"), K("Ctrl+Z","Отменить"), K("Ctrl+Alt+R","Окно рендера")),
  App("VLC media player","Видео и звук","vlc.exe",
   K("Space","Воспроизведение или пауза"), K("F","Полноэкранный режим"), K("S","Стоп"), K("N","Следующий файл"),
   K("P","Предыдущий файл"), K("V","Переключить субтитры"), K("B","Переключить аудиодорожку"), K("A","Соотношение сторон")),

  // Общение
  App("Microsoft Teams","Общение","ms-teams.exe",
   K("Ctrl+E","Поиск"), K("Ctrl+N","Новый чат"), K("Ctrl+Shift+M","Микрофон"), K("Ctrl+Shift+O","Камера"),
   K("Ctrl+Shift+K","Поднять руку на встрече"), K("Ctrl+Shift+E","Панель общего доступа"), K("Ctrl+Shift+Space","Перейти к панели демонстрации"), K("Ctrl+.","Список сочетаний")),
  App("Zoom Workplace","Общение","Zoom.exe",
   K("Alt+A","Микрофон"), K("Alt+V","Камера"), K("Alt+S","Начать или остановить демонстрацию"), K("Alt+Y","Поднять или опустить руку"),
   K("Alt+H","Чат встречи"), K("Alt+U","Участники"), K("Alt+F","Полноэкранный режим"), K("Alt+Q","Окно выхода из встречи")),
  App("Discord","Общение","Discord.exe",
   K("Ctrl+K","Быстрый переход"), K("Ctrl+F","Поиск"), K("Ctrl+Shift+M","Микрофон"), K("Ctrl+Shift+D","Заглушить звук"),
   K("Alt+Up","Предыдущий канал"), K("Alt+Down","Следующий канал"), K("Ctrl+Shift+I","Входящие"), K("Ctrl+/","Список сочетаний")),
  App("Slack","Общение","slack.exe",
   K("Ctrl+K","Быстрый переход"), K("Ctrl+F","Поиск в разговоре"), K("Ctrl+Shift+K","Личные сообщения"), K("Ctrl+Shift+M","Активность"),
   K("Ctrl+Shift+L","Обзор каналов"), K("Alt+Up","Предыдущий разговор"), K("Alt+Down","Следующий разговор"), K("Ctrl+/","Список сочетаний")),
  App("Telegram Desktop","Общение","Telegram.exe",
   K("Ctrl+F","Поиск в чате"), K("Ctrl+K","Поиск чатов"), K("Alt+Up","Предыдущий чат"), K("Alt+Down","Следующий чат"),
   K("Ctrl+0","Избранное"), K("Ctrl+1","Первая папка"), K("Ctrl+2","Вторая папка"), K("Esc","Закрыть поиск или вернуться")),

  // Система
  App("Spotify","Система","Spotify.exe",
   K("Space","Воспроизведение или пауза"), K("Ctrl+Right","Следующая композиция"), K("Ctrl+Left","Предыдущая композиция"), K("Ctrl+Up","Увеличить громкость"),
   K("Ctrl+Down","Уменьшить громкость"), K("Ctrl+N","Создать плейлист"), K("Ctrl+K","Поиск"), K("Ctrl+S","Перемешать")),
  App("7-Zip File Manager","Система","7zFM.exe",
   K("F2","Переименовать"), K("F3","Просмотреть файл"), K("F5","Копировать"), K("F6","Переместить"),
   K("F7","Создать папку"), K("Alt+F","Меню файла"), K("Backspace","На уровень выше"), K("Ctrl+A","Выделить всё")),
  App("Проводник Windows","Система","explorer.exe",
   K("Ctrl+L","Адресная строка"), K("Ctrl+T","Новая вкладка"), K("Ctrl+W","Закрыть вкладку"), K("Ctrl+Shift+N","Новая папка"),
   K("F2","Переименовать"), K("Alt+Enter","Свойства"), K("Alt+Up","На уровень выше"), K("Ctrl+E","Поиск")),
 };

 static AssignmentPreset App(string name,string category,string executable,params PresetAction[] shortcuts){
  if(shortcuts.Length!=8)throw new ArgumentException("Eight application shortcuts required: "+name);
  var workflow=Workflow(category).Where(a=>!shortcuts.Any(s=>s.Value.Hex==a.Value.Hex)).Take(4);
  var desktop=new[]{K("Win+Shift+S","Снимок области"),K("Win+V","История буфера обмена"),
   K("Win+Tab","Представление задач"),K("Win+D","Показать рабочий стол")};
  var volume=new[]{AssignmentPreset.Media("Звук системы: выключить или включить",226),AssignmentPreset.Media("Звук системы: тише",234),AssignmentPreset.Media("Звук системы: громче",233)};
  var media=new[]{AssignmentPreset.Media("Медиа: воспроизведение или пауза",205),AssignmentPreset.Media("Медиа: предыдущий трек",182),AssignmentPreset.Media("Медиа: следующий трек",181)};
  var scroll=new[]{K("Home","Клавиша Home"),AssignmentPreset.Wheel("Прокрутить вниз",false),AssignmentPreset.Wheel("Прокрутить вверх",true)};
  var navigation=category=="Браузеры"?new[]{K("Ctrl+0","Обычный масштаб"),K("Ctrl+Shift+Tab","Предыдущая вкладка"),K("Ctrl+Tab","Следующая вкладка")}:
   category=="Видео и звук"&&name!="OBS Studio"?new[]{K("Space","Пробел"),K("Left","Стрелка влево"),K("Right","Стрелка вправо")}:
   new[]{K("Esc","Клавиша Esc"),K("Page Down","Клавиша Page Down"),K("Page Up","Клавиша Page Up")};
  return new AssignmentPreset(name,category,executable,shortcuts.Concat(workflow).Concat(desktop).Concat(volume).Concat(media).Concat(scroll).Concat(navigation).ToArray());
 }

 static PresetAction[] Workflow(string category){
  if(category=="Браузеры")return new[]{K("F5","Обновить страницу"),K("Ctrl+F","Найти на странице"),K("Ctrl+P","Печать"),K("F11","Полноэкранный режим"),K("F6","Переместить фокус")};
  if(category=="Разработка")return new[]{K("Ctrl+F","Ctrl+F · поиск в текущем окне"),K("Ctrl+Z","Ctrl+Z · отмена"),K("Ctrl+C","Копировать"),K("Ctrl+V","Вставить"),K("Shift+Tab","Предыдущее поле")};
  if(category=="Видео и звук")return new[]{K("Ctrl+Z","Отменить"),K("Ctrl+C","Копировать"),K("Ctrl+V","Вставить"),K("Ctrl+A","Выделить всё"),K("Esc","Клавиша Esc"),K("Tab","Клавиша Tab"),K("Delete","Клавиша Delete")};
  return new[]{K("Ctrl+Z","Отменить"),K("Ctrl+C","Копировать"),K("Ctrl+V","Вставить"),
   K("Ctrl+X","Вырезать"),K("Ctrl+A","Выделить всё"),K("Tab","Клавиша Tab"),K("Shift+Tab","Клавиши Shift+Tab")};
 }

 static PresetAction K(string chord,string action){
  var parts=chord.Split('+');
  byte modifiers=0;
  foreach(var part in parts.Take(parts.Length-1)){
   switch(part){case "Ctrl":modifiers|=1;break;case "Shift":modifiers|=2;break;case "Alt":modifiers|=4;break;case "Win":modifiers|=8;break;default:throw new ArgumentException(chord);}
  }
  string key=parts.Last();
  switch(key){case "Left":key="←";break;case "Right":key="→";break;case "Up":key="↑";break;case "Down":key="↓";break;case "Space":key="Пробел";break;case "Semicolon":key=";";break;}
  return new PresetAction(action,new Assignment{Type=32,A=modifiers,B=KeyCatalog.ParseKey(key)});
 }
}
}
