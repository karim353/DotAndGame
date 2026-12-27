# Карта проекта

`DotAndGame.sln` объединяет восемь проектов в корне. `Directory.Build.props` включает nullable, неявные импорты и C# 14. `.gitignore` исключает временные сборки, профили WebView, локальную диагностику и публикации. В каждом разделе ссылка на csproj показывает целевую платформу, пакеты и прямые ссылки.

Начните с двух Program.cs, затем откройте MessageConnection, GameServer и GameClient. Сценарий хода удобно читать от Lobby.Play до GameEngine.Apply и обратно через Broadcast.

## [DotAndGame.Core](../DotAndGame.Core/DotAndGame.Core.csproj)

| Файл | За что отвечает |
|---|---|
| [CardCatalog.cs](../DotAndGame.Core/CardCatalog.cs) | Определения карт, физические копии и отпечаток набора. Сравните All[id] и Get(instance). |
| [GameEngine.cs](../DotAndGame.Core/GameEngine.cs) | Конструктор раздаёт карты. View готовит проекцию, Apply проверяет решение, BeginTurn запускает ход. |
| [Effects/GameEngine.Effects.cs](../DotAndGame.Core/Effects/GameEngine.Effects.cs) | Часть того же GameEngine. Выбор карт, оплата, обмен, сбор с игроков и переход к следующему шагу. |
| [UnicornRules.cs](../DotAndGame.Core/UnicornRules.cs) | Подсчёт единорогов и букв в их именах, условия победы и версия правил. |
| [Models/CardDefinition.cs](../DotAndGame.Core/Models/CardDefinition.cs) | Описание вида карты, число экземпляров и порядок операций. |
| [Models/Player.cs](../DotAndGame.Core/Models/Player.cs) | Изменяемые зоны одного места, защита, заморозка и лимит. |
| [Models/PlayerView.cs](../DotAndGame.Core/Models/PlayerView.cs) | Открытые сведения об игроке без состава руки. |
| [Models/GameState.cs](../DotAndGame.Core/Models/GameState.cs) | Персональный вид стола с рукой и разрешёнными действиями. |
| [Models/Score.cs](../DotAndGame.Core/Models/Score.cs) | Число очков, цель шкалы и подпись результата. |
| [Models/Move.cs](../DotAndGame.Core/Models/Move.cs) | Ключ действия из вида хода, номера карты и индекса цели. |
| [Models/GameEvent.cs](../DotAndGame.Core/Models/GameEvent.cs) | Запись видимого журнала для интерфейса и анимаций. |
| [Enums/CardType.cs](../DotAndGame.Core/Enums/CardType.cs) | Семь типов карт. Имя типа задаёт CSS-класс. |
| [Enums/Effect.cs](../DotAndGame.Core/Enums/Effect.cs) | Операции и пассивные свойства, используемые каталогом. |
| [Enums/GamePhase.cs](../DotAndGame.Core/Enums/GamePhase.cs) | Семь стадий от добора до итога. |
| [Enums/MoveType.cs](../DotAndGame.Core/Enums/MoveType.cs) | Одиннадцать вариантов решения в текущем состоянии. |
| [TestAccess.cs](../DotAndGame.Core/TestAccess.cs) | Открывает внутренние игровые зоны только тестовой сборке для подготовки позиций. |

## [DotAndGame.Protocol](../DotAndGame.Protocol/DotAndGame.Protocol.csproj)

| Файл | За что отвечает |
|---|---|
| [MessageType.cs](../DotAndGame.Protocol/MessageType.cs) | Коды внешнего протокола с фиксированными номерами. |
| [NetworkMessage.cs](../DotAndGame.Protocol/NetworkMessage.cs) | Оболочка Type и Payload, версия 3 и преобразование DTO в JSON и обратно. |
| [MessageConnection.cs](../DotAndGame.Protocol/MessageConnection.cs) | Кадры в произвольном потоке, лимит длины, полное чтение и сериализация записей. |
| [ServerInfo.cs](../DotAndGame.Protocol/ServerInfo.cs) | Форма UDP-объявления и поиск доступных столов. |
| [Messages/JoinMessage.cs](../DotAndGame.Protocol/Messages/JoinMessage.cs) | Имя, номер портрета, ключ первого места и отпечаток набора. |
| [Messages/ReconnectMessage.cs](../DotAndGame.Protocol/Messages/ReconnectMessage.cs) | Идентификатор сессии, секрет и отпечаток набора при возврате. |
| [Messages/WelcomeMessage.cs](../DotAndGame.Protocol/Messages/WelcomeMessage.cs) | Подтверждённое место с данными для следующего входа. |
| [Messages/PlayerInfo.cs](../DotAndGame.Protocol/Messages/PlayerInfo.cs) | Публичный профиль и общая проверка имени и портрета. |
| [Messages/LobbyMessage.cs](../DotAndGame.Protocol/Messages/LobbyMessage.cs) | Id и число для готовности, таймера и команд в комнате. |
| [Messages/PlayCardMessage.cs](../DotAndGame.Protocol/Messages/PlayCardMessage.cs) | Номер разыгрываемой карты и цель с ревизией. |
| [Messages/MoveMessage.cs](../DotAndGame.Protocol/Messages/MoveMessage.cs) | Остальные ходы, включая ответы и промежуточный выбор. |
| [Messages/GameStateMessage.cs](../DotAndGame.Protocol/Messages/GameStateMessage.cs) | Снимок комнаты, собственное место и необязательный вид партии. |
| [Messages/TimeMessage.cs](../DotAndGame.Protocol/Messages/TimeMessage.cs) | Остаток времени с ревизией состояния. |
| [Messages/PingMessage.cs](../DotAndGame.Protocol/Messages/PingMessage.cs) | Метка времени запроса Ping и ответа Pong. |
| [Messages/ErrorMessage.cs](../DotAndGame.Protocol/Messages/ErrorMessage.cs) | Текст отказа для игрока. |

## [DotAndGame.Server](../DotAndGame.Server/DotAndGame.Server.csproj)

| Файл | За что отвечает |
|---|---|
| [GameServer.cs](../DotAndGame.Server/GameServer.cs) | Запуск слушателя, очередь, фоновые задачи и освобождение ресурсов. |
| [ClientSession.cs](../DotAndGame.Server/ClientSession.cs) | Один TcpClient, его TLS, чтение запросов и отдельный писатель. |
| [LobbyMember.cs](../DotAndGame.Server/LobbyMember.cs) | Профиль, связь с текущей сессией, резерв и история Id после обрыва. |
| [Lobby.cs](../DotAndGame.Server/Lobby.cs) | Вход, проверка команд, запуск движка, пауза, Tick и индивидуальная рассылка. |
| [TurnTimer.cs](../DotAndGame.Server/TurnTimer.cs) | Основной бюджет хода и отдельные секунды решения. |
| [TestAccess.cs](../DotAndGame.Server/TestAccess.cs) | Даёт тестам доступ к внутренним операциям очереди и комнаты. |
| [Security/ServerCertificate.cs](../DotAndGame.Server/Security/ServerCertificate.cs) | Создание временного сертификата хоста и загрузка ключа для Windows. |

## [DotAndGame.Client](../DotAndGame.Client/DotAndGame.Client.csproj)

| Файл | За что отвечает |
|---|---|
| [GameClient.cs](../DotAndGame.Client/GameClient.cs) | TLS, вход, восстановление, команды, пинг, снимок и события Received и Lost. |
| [Bot.cs](../DotAndGame.Client/Bot.cs) | Действует через GameClient и выбирает вариант из Legal по приоритету. |

## [DotAndGame.Server.Console](../DotAndGame.Server.Console/DotAndGame.Server.Console.csproj)

| Файл | За что отвечает |
|---|---|
| [Program.cs](../DotAndGame.Server.Console/Program.cs) | Порт, режим LAN, вывод отпечатка и ключа хоста, остановка по Enter. |

## [DotAndGame.Client.Console](../DotAndGame.Client.Console/DotAndGame.Client.Console.csproj)

| Файл | За что отвечает |
|---|---|
| [Program.cs](../DotAndGame.Client.Console/Program.cs) | Аргументы подключения, ввод ключа и запуск ConsoleTable. |
| [ConsoleTable.cs](../DotAndGame.Client.Console/ConsoleTable.cs) | Показ стола в терминале и отправка команд по тексту или номеру. |

## [DotAndGame.App](../DotAndGame.App/DotAndGame.App.csproj)

| Файл | За что отвечает |
|---|---|
| [MauiProgram.cs](../DotAndGame.App/MauiProgram.cs) | Создание MAUI и регистрация BlazorWebView. |
| [App.xaml](../DotAndGame.App/App.xaml) | Корневое приложение GameApplication. |
| [App.xaml.cs](../DotAndGame.App/App.xaml.cs) | Окно, корневой компонент, полноэкранный режим и получение снимков WebView2. |
| [_Imports.razor](../DotAndGame.App/_Imports.razor) | Общие пространства имён компонентов. |
| [Components/Layout/GameShell.razor](../DotAndGame.App/Components/Layout/GameShell.razor) | Выбор страницы, профиль, поиск, лобби, настройки, пауза и итог. |
| [Components/Layout/GameShell.razor.cs](../DotAndGame.App/Components/Layout/GameShell.razor.cs) | Связывает навигацию, события клиента, запуск локального хоста и демо. |
| [Components/Layout/GameShell.Verification.cs](../DotAndGame.App/Components/Layout/GameShell.Verification.cs) | Сверка раздачи в четырёх окнах. Диагностика с захватом WebView2 доступна только в Windows. |
| [Components/Pages/HomePage.razor](../DotAndGame.App/Components/Pages/HomePage.razor) | Меню с событиями перехода и создания стола. |
| [Components/Pages/CollectionPage.razor](../DotAndGame.App/Components/Pages/CollectionPage.razor) | Фильтр, сортировка, поиск и просмотр описания карты. |
| [Components/Pages/RulesPage.razor](../DotAndGame.App/Components/Pages/RulesPage.razor) | Краткое объяснение действующих правил. |
| [Components/Pages/GameTable.razor](../DotAndGame.App/Components/Pages/GameTable.razor) | Разметка стола, руки, журнала, целей и открытых карт. |
| [Components/Pages/GameTable.razor.cs](../DotAndGame.App/Components/Pages/GameTable.razor.cs) | Выбор, просмотр, обработка drop и обратный вызов OnMove. |
| [Components/Shared/Foal.razor](../DotAndGame.App/Components/Shared/Foal.razor) | SVG малыша с цветом гривы по карте. |
| [Components/Shared/Face.razor](../DotAndGame.App/Components/Shared/Face.razor) | Лицевая сторона карты и выбор иллюстрации. |
| [Components/Shared/Portrait.razor](../DotAndGame.App/Components/Shared/Portrait.razor) | Выбор одного из портретов и его CSS-класса. |
| [Components/Shared/LobbySeats.razor](../DotAndGame.App/Components/Shared/LobbySeats.razor) | Четыре места, готовность и состояние подключения. |
| [Services/LocalProfile.cs](../DotAndGame.App/Services/LocalProfile.cs) | Загрузка и сохранение имени и номера портрета по ключу профиля. |
| [Services/LocalTable.cs](../DotAndGame.App/Services/LocalTable.cs) | Передаёт следующему окну порт и открытый отпечаток через временное приглашение, проверяет и удаляет его. |
| [Platforms/MacCatalyst/Program.cs](../DotAndGame.App/Platforms/MacCatalyst/Program.cs) | Запускает UIKit и MAUI на Mac. |
| [Info.plist](../DotAndGame.App/Platforms/MacCatalyst/Info.plist) | Сцена, значок и назначение доступа к локальной сети. |
| [Entitlements.plist](../DotAndGame.App/Platforms/MacCatalyst/Entitlements.plist) | Разрешения песочницы на приём и создание сетевых соединений. |
| [Platforms/Windows/App.xaml](../DotAndGame.App/Platforms/Windows/App.xaml) | Корневой WinUI-компонент. |
| [Platforms/Windows/App.xaml.cs](../DotAndGame.App/Platforms/Windows/App.xaml.cs) | Точка входа Windows вызывает MauiProgram. |
| [Platforms/Windows/app.manifest](../DotAndGame.App/Platforms/Windows/app.manifest) | Параметры DPI и длинных путей. |
| [Platforms/Windows/Package.appxmanifest](../DotAndGame.App/Platforms/Windows/Package.appxmanifest) | Описание приложения, визуальные ресурсы и возможности Windows. |
| [Resources/AppIcon/club.svg](../DotAndGame.App/Resources/AppIcon/club.svg) | Источник значка приложения. |
| [wwwroot/index.html](../DotAndGame.App/wwwroot/index.html) | Контейнер #app, подключение CSS, JavaScript и Blazor. |
| [wwwroot/app.css](../DotAndGame.App/wwwroot/app.css) | Цвета, элементы управления, навигация, окна и карточки. |
| [wwwroot/table.css](../DotAndGame.App/wwwroot/table.css) | Поле, стопки, веер и реакция на перенос карты. |
| [wwwroot/portraits.css](../DotAndGame.App/wwwroot/portraits.css) | Композиция меню и кадрирование персонажей. |
| [wwwroot/club.js](../DotAndGame.App/wwwroot/club.js) | Звук, музыка, анимации, имитация жестов и измерения. |

## [DotAndGame.Tests](../DotAndGame.Tests/DotAndGame.Tests.csproj)

| Файл | За что отвечает |
|---|---|
| [Core/RulesTests.cs](../DotAndGame.Tests/Core/RulesTests.cs) | Раздача, запрет чужого хода, финиш, отмены и 200 партий. |
| [Core/TestMatch.cs](../DotAndGame.Tests/Core/TestMatch.cs) | Подготовка партии с выбранными малышами. |
| [Core/UnicornTests.cs](../DotAndGame.Tests/Core/UnicornTests.cs) | Раздача, выбор малышей, эффекты карт и условия победы. |
| [Core/CatalogTests.cs](../DotAndGame.Tests/Core/CatalogTests.cs) | Сценарии по 60 определениям каталога. |
| [Core/EditionTests.cs](../DotAndGame.Tests/Core/EditionTests.cs) | Подсчёт копий и зависимость отпечатка от состава. |
| [Core/RuleRegressionTests.cs](../DotAndGame.Tests/Core/RuleRegressionTests.cs) | Необязательные возвраты, прекращение цепочки при пустой колоде и проверка границ API. |
| [Core/SnapshotTests.cs](../DotAndGame.Tests/Core/SnapshotTests.cs) | Независимость копий массивов от движка. |
| [Protocol/MessageConnectionTests.cs](../DotAndGame.Tests/Protocol/MessageConnectionTests.cs) | Фрагментация, конкурентные записи, формат, пределы, отмена и EOF. |
| [Server/HandshakeTests.cs](../DotAndGame.Tests/Server/HandshakeTests.cs) | Проверка каталога до резервирования места. |
| [Server/ReservationTests.cs](../DotAndGame.Tests/Server/ReservationTests.cs) | Освобождение просроченного места с подставными часами. |
| [Server/NetworkTests.cs](../DotAndGame.Tests/Server/NetworkTests.cs) | Живые TLS-сессии, полномочия хоста, портреты, пауза, восстановление, таймер и результат. |

## Ресурсы, запуск и отчёты

В `DotAndGame.App/wwwroot/assets` каталоги avatars и characters содержат портреты, backgrounds — фоны, icons — кнопки, decorations — декоративные элементы, cards/backs — рубашку, cards/illustrations — SVG по номерам определений. Подробнее в [описании материалов](ASSETS.md) и [дизайне](DESIGN_SYSTEM.md).

| Скрипт | Назначение |
|---|---|
| [build.ps1](../scripts/build.ps1) | Собирает solution в Release |
| [test.ps1](../scripts/test.ps1) | Запускает MSTest и записывает TRX |
| [common.ps1](../scripts/common.ps1) | Находит exe, при отсутствии собирает, запускает процесс |
| [run.ps1](../scripts/run.ps1) | Открывает обычное меню |
| [demo-with-bots.ps1](../scripts/demo-with-bots.ps1) | Передаёт --bots и необязательный seed |
| [demo-four-clients.ps1](../scripts/demo-four-clients.ps1) | Координирует четыре процесса через временный файл с портом и отпечатком. С -Verify сверяет ответы |
| [4-clients.command](../scripts/4-clients.command) | На Mac создаёт идентификатор стола и запускает четыре процесса с разными номерами мест |

В [README](../README.md) собраны команды запуска. В `docs/media` лежат кадры из приложения. Папка `artifacts` предназначена для локальной сборки и файлов релиза. Исходная выгрузка курса и рабочая графика в `references` остаются у автора. Для сборки нужны только файлы репозитория. `.gitattributes` задаёт правила обработки текстовых и двоичных файлов.
