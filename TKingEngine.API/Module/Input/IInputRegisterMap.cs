using TKingEngine.API.Module.Input.Action.Type;

namespace TKingEngine.API.Module.Input
{
    public interface IInputRegisterMap
    {
        void CreateMap(string name, int priority = 0);

        IInputBindingBuilder Action(
            string          mapName,
            string          actionName,
            InputActionType actionType
        );
    }
}
