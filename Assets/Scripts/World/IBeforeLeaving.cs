using System;

namespace Shredmancer.World
{
    // For a screen with work in it that could get lost. Before the menu opens another scene it calls this,
    // and the screen calls leave() once that's fine, for example after asking about unsaved changes.
    public interface IBeforeLeaving
    {
        void BeforeLeaving(Action leave);
    }
}
