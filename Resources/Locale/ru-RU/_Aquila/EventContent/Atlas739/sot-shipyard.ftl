# Работа выполнена Claude (Anthropic).
# Верфь SoT: названия прототипов, окно консоли, фразы консоли и ошибки.

# --- Прототипы ---
ent-SotShipyardConsoleAthena = консоль верфи Афины
    .desc = Здесь Афина покупает, продаёт и пересоздаёт корабли. Оплата идёт с общего счёта фракции.
    .suffix = SoT, Афина
ent-SotShipyardConsoleReapers = консоль верфи Жнецов
    .desc = Здесь Жнецы покупают, продают и пересоздают корабли. Оплата идёт с общего счёта фракции.
    .suffix = SoT, Жнецы
ent-SotShipyardDockAthena = шлюз верфи Афины
    .desc = Сюда стыкуются корабли, купленные Афиной. Пока шлюз занят, купить новый корабль нельзя.
    .suffix = SoT, Афина
ent-SotShipyardDockReapers = шлюз верфи Жнецов
    .desc = Сюда стыкуются корабли, купленные Жнецами. Пока шлюз занят, купить новый корабль нельзя.
    .suffix = SoT, Жнецы

# --- Корабли (заглушки: названия и описания подставьте свои) ---
sot-vessel-athena-small-name = Opolon
sot-vessel-athena-small-desc = Старая и проржавевшая машина, прошедшая через множество битв. Из серии легких эсминцев типа "Раскол", широко применявшихся в охране конвоев и охоте на пиратов с рейдерскими отрядами кораблей.{"\u000A"}Благодаря торпедам с активным наведением может вести бой на огромных дистанциях. А с помощью 220-мм артиллерийской пушки на носу может разрывать корпуса на части. Несмотря на свое текущее состояние, способен вести бой наравне со многими современными кораблями. Рассчитан на небольшой экипаж, максимальная скорость - 25 узлов.
sot-vessel-athena-medium-name = Средний корабль Афины
sot-vessel-athena-medium-desc = Вместительный корабль для крупного экипажа.
sot-vessel-reapers-small-name = Opolon
sot-vessel-reapers-small-desc = Старая и проржавевшая машина, прошедшая через множество битв. Из серии легких эсминцев типа "Раскол", широко применявшихся в охране конвоев и охоте на пиратов с рейдерскими отрядами кораблей.{"\u000A"}Благодаря торпедам с активным наведением может вести бой на огромных дистанциях. А с помощью 220-мм артиллерийской пушки на носу может разрывать корпуса на части. Несмотря на свое текущее состояние, способен вести бой наравне со многими современными кораблями. Рассчитан на небольшой экипаж, максимальная скорость - 25 узлов.
sot-vessel-reapers-medium-name = Средний корабль Жнецов
sot-vessel-reapers-medium-desc = Вместительный корабль для крупного экипажа.

# --- Окно ---
sot-shipyard-window-title = Верфь
sot-shipyard-balance = Счёт фракции: { $balance } кр.
sot-shipyard-balance-none = Счёт фракции недоступен
sot-shipyard-hint = Лидер действует сразу, остальные предлагают и голосуют.

sot-shipyard-tab-buy = Покупка
sot-shipyard-tab-ships = Мои корабли ({ $count })
sot-shipyard-ships-none = Купленных кораблей нет
sot-shipyard-ship-row = { $id }: { $name }
sot-shipyard-ship-docked = В доке верфи
sot-shipyard-ship-away = Вне дока
sot-shipyard-vessel-unknown = Неизвестный корабль
sot-shipyard-id-label = ID корабля:
sot-shipyard-id-none = Свободных ID нет
sot-shipyard-id-option = { $id }

sot-shipyard-dock-missing = Шлюз верфи не найден
sot-shipyard-dock-free = Шлюз верфи свободен
sot-shipyard-dock-occupied = Шлюз верфи занят

sot-shipyard-size-small = малый
sot-shipyard-size-medium = средний
sot-shipyard-size-large = большой
sot-shipyard-vessel-row = { $name } ({ $size }), { $price } кр.

sot-shipyard-button-buy = Купить
sot-shipyard-button-recreate = Пересоздать ({ $price } кр., только в доке)
sot-shipyard-button-sell = Продать (вернут { $price } кр.)
sot-shipyard-button-vote = Поддержать
sot-shipyard-button-vote-revoke = Снять голос
sot-shipyard-button-cancel = Отменить предложение

sot-shipyard-proposal = { $name } предлагает: { $action }.
sot-shipyard-votes = Голосов: { $votes } из { $required }, осталось { $seconds } с
sot-shipyard-votes-wait = Голосов: { $votes } из { $required }. Решение будет принято через { $seconds } с

sot-shipyard-action-buy = купить "{ $vessel }" с ID { $id }
sot-shipyard-action-recreate = пересоздать корабль { $id }
sot-shipyard-action-sell = продать корабль { $id }

# --- Фразы консоли в чат ---
sot-shipyard-say-proposal = { $name } предлагает: { $action }. Голосуйте на консоли верфи.
sot-shipyard-say-proposal-cancelled = Предложение отменено.
sot-shipyard-say-proposal-expired = Время голосования вышло, предложение отклонено.
sot-shipyard-say-proposal-passed = Большинство за. Выполняю.
sot-shipyard-say-bought = Куплен корабль "{ $vessel }" с ID { $id } за { $price } кр. Он стыкуется со шлюзом верфи.
sot-shipyard-say-sold = Корабль { $id } продан. Возвращено { $price } кр.
sot-shipyard-say-recreating = Корабль { $id } пересоздаётся. Плата { $price } кр.
sot-shipyard-say-recreated = Корабль "{ $vessel }" (ID { $id }) пересоздан и пристыкован.
sot-shipyard-say-recreate-failed = Не удалось пересоздать корабль. Возвращено { $price } кр.

# --- Всплывающие подсказки и ошибки ---
sot-shipyard-popup-wrong-faction = Верфью пользуется только своя фракция.
sot-shipyard-popup-proposal-active = Уже идёт голосование, дождитесь его конца.
sot-shipyard-popup-no-proposal = Сейчас нет предложения для голосования.
sot-shipyard-popup-cannot-vote = Голосовать могут живые члены фракции, стоящие рядом с консолью.
sot-shipyard-popup-cannot-cancel = Отменить может лидер или автор предложения.

sot-shipyard-error-busy = Верфь занята: корабль пересоздаётся.
sot-shipyard-error-no-account = У станции нет счёта фракции.
sot-shipyard-error-no-dock = Шлюз верфи не найден на этом корабле.
sot-shipyard-error-no-vessel = Такого корабля нет в каталоге вашей фракции.
sot-shipyard-error-bad-id = Этот ID корабля недоступен: выберите свободный ID.
sot-shipyard-error-dock-occupied = Шлюз верфи занят. Освободите его, чтобы купить корабль.
sot-shipyard-error-no-funds = На счёте фракции не хватает кредитов.
sot-shipyard-error-no-ship = Такого купленного корабля нет.
sot-shipyard-error-ship-away = Пересоздать можно только корабль, стоящий в доке верфи.
sot-shipyard-error-ship-busy = Корабль в прыжке или в бою.
sot-shipyard-error-crew-aboard = На борту корабля есть живые существа.
sot-shipyard-error-load-failed = Не удалось загрузить корабль. Кредиты возвращены.
sot-shipyard-error-dock-failed = Корабль не удалось состыковать: у шлюза верфи не хватает свободного места для корпуса. Кредиты возвращены.
sot-shipyard-error-ship-no-dock = На корабле нет стыковочного шлюза. Кредиты возвращены.
