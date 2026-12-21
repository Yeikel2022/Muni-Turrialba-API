namespace MuniTurrialbaAPI.Entities
{
    public class JwtRefreshEntitie
    {
        /* Son los datos que representan -
         * las columnas de la tabla: "Inicio_Sesion". 
         * 
         * Nota: Esto es para mostrar el token refrescado -
         * del usuario(a). */
        public int Id { get; set; }
        public string? Token_Acceso { get; set; }
        public string? Token_Refrescado { get; set; }
        public int Id_Usuario { get; set; }
    }
}
