admin-antags-tab-open = Open antagonist menu

admin-antag-menu-title = Antagonist menu
admin-antag-menu-show-all = Show all players
admin-antag-menu-refresh = Refresh
admin-antag-menu-count = Antagonists: { $antags }, minds: { $total }
admin-antag-menu-empty = No antagonists found.
admin-antag-menu-entry = { $name } ({ $username })
admin-antag-menu-entry-roles = { $name } [{ $roles }]
admin-antag-menu-no-selection = Select a player in the list.
admin-antag-menu-username = Player: { $username }
admin-antag-menu-roles = Roles: { $roles }
admin-antag-menu-no-roles = No antagonist roles
admin-antag-menu-unknown-name = Unknown

admin-antag-menu-grant-role = Grant role:
admin-antag-menu-remove-role = Remove role:
admin-antag-menu-grant = Grant
admin-antag-menu-remove = Remove

admin-antag-menu-objectives = Objectives
admin-antag-menu-no-objectives = No objectives.
admin-antag-menu-remove-all-objectives = Remove all objectives
admin-antag-menu-add-objective = Add objective
admin-antag-menu-add = Add
admin-antag-menu-add-custom-objective = Custom objective
admin-antag-menu-custom-objective-title = Title
admin-antag-menu-custom-objective-description = Description
admin-antag-menu-add-custom = Add custom
admin-antag-menu-objective-completed = Completed
admin-antag-menu-objective-not-completed = Not completed
admin-antag-menu-objective-count = { $current } / { $target }
admin-antag-menu-objective-progress = Progress: { $percent }%
admin-antag-menu-objective-set = Set
admin-antag-menu-objective-plus = +1
admin-antag-menu-objective-minus = -1
admin-antag-menu-objective-remove = Remove

admin-antag-menu-error-objective-prototype = That prototype is not an objective.
admin-antag-menu-error-add-objective = The objective could not be assigned to this mind.
admin-antag-menu-error-no-counter = This objective has no counter.
admin-antag-menu-error-role-prototype = Failed to grant the role: no matching game rule was found.
admin-antag-menu-error-role-invalid = Failed to grant the role: invalid antagonist prototype.
admin-antag-menu-error-role-already = Failed to grant the role: the player already has this role.
admin-antag-menu-error-role-player = Failed to grant the role: the player has no body, is not in the game or has no current mind.
admin-antag-menu-error-role-failed = Failed to grant the role: the role was not applied.
admin-antag-menu-error-empty-objective = Enter an objective title.
admin-antag-menu-error-not-custom = This objective is not a custom one.

objective-issuer-admin = Administrator
ent-AdminCustomObjective = custom objective
    .desc = An objective added by an administrator.

ent-MindRoleAdminGenericSoloAntagonist = Admin Role (Solo Antagonist)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericTeamAntagonist = Admin Role (Team Antagonist)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericFreeAgent = Admin Role (Free Agent)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-MindRoleAdminGenericSiliconAntagonist = Admin Role (Silicon Antagonist)
    .desc = { ent-BaseMindRoleAntag.desc }
ent-AdminGenericAntagRule = Admin antagonist grant
    .desc = Game rule for granting generic antagonist roles by an administrator.

cmd-antagmenu-desc = Opens the antagonist menu.
cmd-antagmenu-help = Usage: antagmenu
