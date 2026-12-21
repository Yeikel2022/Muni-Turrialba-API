using MuniTurrialbaAPI.Entities;
using MuniTurrialbaAPI.Models;
using System.Security.Claims;

namespace MuniTurrialbaAPI.Repositories
{
    public interface IJwtRepository
    {
        /* |===========| Son los principales métodos que realizara el API |===========| 
           |===========|              pero solo es su mención.            |===========| */


        /* NOTA: Se le coloco el: " ? " en ciertos métodos para que cuando se usen -
         * puedan aceptar valores nulos. */
        JwtRefreshCreateDto? crearTokenJWT(IEnumerable<Claim> claimsDelToken, bool respuestaOpcionParametrizado);
        Task<bool?> ActualizarTokenJWT(JwtRefreshCreateDto tokenParametrizado, DateTime ultimaConexionParametrizada);
        Task<ClaimsPrincipal?> validarTokenJWT(JwtRefreshCreateDto tokensParametrizados);


        Task<ExtensionInicioSesionEntitie?>? ObtenerUltimaConexion_PorTokenUsuario(JwtRefreshCreateDto tokenParametrizado);
    }
}
