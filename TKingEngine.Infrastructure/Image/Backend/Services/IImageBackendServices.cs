using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    internal interface IImageBackendServices
    {
        IImageService CreateService(ILogger logger);
    }
}
