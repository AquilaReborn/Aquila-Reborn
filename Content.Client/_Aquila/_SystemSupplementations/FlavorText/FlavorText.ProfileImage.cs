using Robust.Client.UserInterface;

namespace Content.Client.FlavorText;

public sealed partial class FlavorText
{
    /// <summary>
    /// Помещает редактор изображения персонажа в нижнюю часть вкладки "Описание".
    /// </summary>
    /// <param name="editor">Редактор изображения персонажа.</param>
    public void SetImageEditor(Control editor)
    {
        if (editor.Parent == CFlavorTextImageContainer)
            return;

        editor.Orphan();
        CFlavorTextImageContainer.AddChild(editor);
    }
}
