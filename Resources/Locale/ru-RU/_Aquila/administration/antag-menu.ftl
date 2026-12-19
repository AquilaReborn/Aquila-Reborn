admin-antags-tab-open = Открыть меню антагонистов

admin-antag-menu-title = Меню антагонистов
admin-antag-menu-show-all = Показывать всех игроков
admin-antag-menu-refresh = Обновить
admin-antag-menu-count = Антагонистов: { $antags }, разумов: { $total }
admin-antag-menu-empty = Антагонисты не найдены.
admin-antag-menu-entry = { $name } ({ $username })
admin-antag-menu-entry-roles = { $name } [{ $roles }]
admin-antag-menu-no-selection = Выберите игрока в списке.
admin-antag-menu-username = Игрок: { $username }
admin-antag-menu-roles = Роли: { $roles }
admin-antag-menu-no-roles = Нет антагонистских ролей
admin-antag-menu-unknown-name = Неизвестный

admin-antag-menu-grant-role = Выдать роль:
admin-antag-menu-remove-role = Снять роль:
admin-antag-menu-grant = Выдать
admin-antag-menu-remove = Снять

admin-antag-menu-objectives = Цели
admin-antag-menu-no-objectives = Целей нет.
admin-antag-menu-remove-all-objectives = Удалить все цели
admin-antag-menu-add-objective = Добавить цель
admin-antag-menu-add = Добавить
admin-antag-menu-add-custom-objective = Своя цель
admin-antag-menu-custom-objective-title = Название
admin-antag-menu-custom-objective-description = Описание
admin-antag-menu-add-custom = Добавить свою
admin-antag-menu-objective-completed = Выполнена
admin-antag-menu-objective-not-completed = Не выполнена
admin-antag-menu-objective-count = { $current } / { $target }
admin-antag-menu-objective-progress = Готово: { $percent }%
admin-antag-menu-objective-set = Задать
admin-antag-menu-objective-plus = +1
admin-antag-menu-objective-minus = -1
admin-antag-menu-objective-remove = Удалить

admin-antag-menu-error-objective-prototype = Этот прототип не является целью.
admin-antag-menu-error-add-objective = Цель не удалось выдать этому разуму.
admin-antag-menu-error-no-counter = У этой цели нет счётчика.
admin-antag-menu-error-role-prototype = Не удалось выдать роль: подходящее игровое правило не найдено.
admin-antag-menu-error-role-invalid = Не удалось выдать роль: некорректный прототип антагониста.
admin-antag-menu-error-role-already = Не удалось выдать роль: у игрока уже есть эта роль.
admin-antag-menu-error-role-player = Не удалось выдать роль: игрок не в теле, не в игре или у него нет текущего разума.
admin-antag-menu-error-role-failed = Не удалось выдать роль: роль не применилась.
admin-antag-menu-error-empty-objective = Укажите название цели.
admin-antag-menu-error-not-custom = Эта цель не является кастомной.

objective-issuer-admin = Администратор
ent-AdminCustomObjective = кастомная цель
    .desc = Цель, добавленная администратором.

ent-MindRoleAdminGenericSoloAntagonist = Соло-антагонист (Админ)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericTeamAntagonist = Командный антагонист (Админ)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericFreeAgent = Свободный агент (Админ)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericSiliconAntagonist = Синтетик антагонист (Админ)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-AdminGenericAntagRule = Админская выдача антагонистов
    .desc = Игровое правило для выдачи общих ролей антагонистов администратором.

cmd-antagmenu-desc = Открывает меню антагонистов.
cmd-antagmenu-help = Использование: antagmenu
