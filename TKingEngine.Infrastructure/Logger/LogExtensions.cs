using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    public static class LogExtensions
    {
        public static string ToCategoryString(this LogCategory category)
        {
            return category.ToString().ToUpper();
        }
    }
}
