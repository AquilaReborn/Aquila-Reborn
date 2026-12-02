using Content.Goobstation.Common.MartialArts;
using Content.Goobstation.Shared.MartialArts.Components;

namespace Content.Goobstation.Shared.MartialArts;

public abstract partial class SharedMartialArtsSystem
{
    /// <summary>
    /// Разрешает выдать системное корпоративное дзюдо сотруднику СБ, у которого уже есть имплант крав-мага.
    /// </summary>
    /// <param name="user">Пользователь, которому выдают дзюдо.</param>
    /// <param name="comp">Компонент выдаваемого боевого искусства.</param>
    /// <returns><see langword="true"/>, если это системное дзюдо и у пользователя есть метка SystemGrantedJudoComponent.</returns>
    private bool CanGrantSystemJudo(EntityUid user, GrantMartialArtKnowledgeComponent comp)
    {
        return comp.MartialArtsForm == MartialArtsForms.CorporateJudo
            && HasComp<SystemGrantedJudoComponent>(user);
    }
}
