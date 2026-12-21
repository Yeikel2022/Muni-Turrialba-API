using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using MuniTurrialbaAPI.Entities;
using MuniTurrialbaAPI.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MuniTurrialbaAPI.Repositories
{
    public class JwtRepository : IJwtRepository
    {
        //                  |==============| Zona de conexión a la BD |==============|

        //Es para el método con la asignación: [1.1]
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;


        /* Asignación: [1.1]
         * Esto es para definir la configuración y la conexión, osea, básicamente trae -
         * la configuración y la conexión que se hizo en el appsettings, y luego lo -
         * llama para que se pueda acceder en este lugar. */
        public JwtRepository(IConfiguration configuration)
        {
            _configuration = configuration;
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        //Sirve para que los métodos de abajo puedan enviar y/o utilizar la BD.
        private SqlConnection CreateConnection() => new SqlConnection(_connectionString);


        //            |==============| Zona de los métodos  |==============|

        /* Estos métodos sirven para crear, actualizar o validar el token del usuario(a) respectivamente. */
        public JwtRefreshCreateDto? crearTokenJWT(IEnumerable<Claim> claimsDelToken, bool respuestaOpcionParametrizado)
        {
            try
            {
                //Esto es para poder encriptar la llave del token:
                var llaveToken = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

                //Aqui se termina de encriptar el token:
                var credenciales = new SigningCredentials(llaveToken, SecurityAlgorithms.HmacSha256);

                /* Aqui lo que se hace es que si el usuario(a) quiere mantener la sesión, entonces el -
                 * sistema le devolvera el token de token acceso y el refrescado respectivamente. */
                if (respuestaOpcionParametrizado == true)
                {
                    //Aqui se crea el token de acceso para el usuario(a):
                    var TokenAccesoGenerado = new JwtSecurityToken(
                        claims: claimsDelToken,
                        expires: DateTime.Now.AddMinutes(45),
                        signingCredentials: credenciales);

                    //Aqui se crea el token refrescado para el usuario(a):
                    var TokenRefrescadoGenerado = new JwtSecurityToken(
                        claims: claimsDelToken,
                        expires: DateTime.Now.AddHours(72), //Son 3 días colocados en horas.
                        signingCredentials: credenciales);


                    /* Se construye el token de acceso y el refrescado con los datos que se pasaron -
                     * por el parametro y las credenciales generadas anteriormente. */
                    JwtRefreshCreateDto TokenListos = new JwtRefreshCreateDto();
                    TokenListos.TokenAcceso = new JwtSecurityTokenHandler().WriteToken(TokenAccesoGenerado);
                    TokenListos.TokenRefrescado = new JwtSecurityTokenHandler().WriteToken(TokenRefrescadoGenerado);

                    return TokenListos;
                }
                else 
                {
                    //Aqui se crea el token de acceso para el usuario(a):
                    var TokenAccesoGenerado = new JwtSecurityToken(
                        claims: claimsDelToken,
                        expires: DateTime.Now.AddMinutes(45),
                        signingCredentials: credenciales);


                    /* Se construye el token de acceso con los datos que se pasaron -
                     * por el parametro y las credenciales generadas anteriormente. */
                    JwtRefreshCreateDto TokenListo = new JwtRefreshCreateDto();
                    TokenListo.TokenAcceso = new JwtSecurityTokenHandler().WriteToken(TokenAccesoGenerado);

                    return TokenListo;
                }
            }
            catch (Exception error)
            {
                //Se coloca el nombre del método en que ocurrio el error.
                string lugarOcurrido = "crearTokenJWT";

                //Se manda a registrar el error que acaba de ocurrir en la BD.
                RegistrarError(error, lugarOcurrido);

                return null;
            }
        }

        public async Task<bool?> ActualizarTokenJWT(JwtRefreshCreateDto tokenParametrizado, DateTime ultimaConexionParametrizada)
        {
            //Crea la conexión hacia la BD.
            using var conexionBD = CreateConnection();

            try
            {
                //Para ejecutar el procedimiento almacenado.
                var resultadoActualizacion = await conexionBD.ExecuteAsync("PROCED_Actualizar_Token",
                    //Se coloca los parametros:
                    new
                    {
                        Token_Acceso = tokenParametrizado.TokenAcceso,
                        Token_Refrescado = tokenParametrizado.TokenRefrescado,
                        Ultima_Conexion = ultimaConexionParametrizada
                    },
                    commandType: System.Data.CommandType.StoredProcedure);


                /* Aqui se valida la respuesta del procedimiento almacenado, esto -
                 * para saber si realmente no pudo actualizar el token del usuario(a), -
                 * y de ese modo mandar un error respectivamente. */
                var respuestaToken = resultadoActualizacion;
                if (respuestaToken == 0)
                {
                    return null;
                }


                /* Se cierra la conexión por temas de buenas prácticas y se devuelve un -
                 * true como respuesta.*/
                conexionBD.Close();

                /* Comandos para poder ver el resultado en las variables en un debug:
                 * Debug.WriteLine("Para ver si la conexión sigue activa: " + conexionBD.State);
                 * Debug.WriteLine("Para ver si la conexión se cerro: " + conexionBD.State);
                 * Debug.WriteLine(resultadoActualizacion.ToString()); */

                return true;
            }
            catch (Exception error)
            {
                /* Comandos para poder ver el resultado en las variables en un debug:
                 * Debug.WriteLine("Para ver si la conexión sigue activa: " + conexionBD.State);
                 * Debug.WriteLine("No se pudo realizar correctamente la operación, " + 
                 * "esto por el siguiente error: " + error); */


                /* Esta validación sirve para evitar un error de tipo: NullException en -
                 * la variable: conexionBD, esto porque puede pasar que la conexión de la BD -
                 * no pueda concretarse, y debido a eso daria un nulo como respuesta, de ahi -
                 * el porque se pone esta validación.
                 * 
                 * Si en dado caso el error no tiene que ver con la conexión de la BD, entonces -
                 * si se podria entrar para cerrar la conexión respectivamente. */
                if (conexionBD != null)
                {
                    //Se cierra la conexión por temas de buenas prácticas.
                    conexionBD.Close();
                }

                //Se coloca el nombre del método en que ocurrio el error.
                string lugarOcurrido = "ActualizarTokenJWT";

                //Se manda a registrar el error que acaba de ocurrir en la BD.
                RegistrarError(error, lugarOcurrido);

                return null;
            }
        }

        public async Task<ClaimsPrincipal?> validarTokenJWT(JwtRefreshCreateDto tokensParametrizados)
        {
            /* Se crea un JwtSecurityTokenHandler para poder comparar el token -
             * que paso el usuario(a) por el parámetro, entre los datos que se -
             * tienen sobre la configuración del token. */
            var tokenHandler = new JwtSecurityTokenHandler();

            //Se trae y se codifica nuevamente la llave de la configuración:
            var llaveSistema = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);

            try
            {
                try
                {
                    /* Aquí se realiza la comparación entre el token de acceso que se paso por -
                     * parametro, entre los datos del sistema que se usaron para crear los tokens. -
                     * Osea, quiere decir que lo que se hace aqui es verificar si tiene las mismas -
                     * credenciales que se utilizaron para hacer los tokens respectivamente. */
                    return tokenHandler.ValidateToken(tokensParametrizados.TokenAcceso, new TokenValidationParameters
                    {
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(llaveSistema),
                        ClockSkew = TimeSpan.Zero
                    }, out _);
                }
                catch (SecurityTokenExpiredException error)
                {
                    /* Si entra aqui, quiere decir que el token de acceso esta expirado. Por lo -
                     * que en este caso lo que se haria seria validar si el token refrescado es -
                     * distinto a nulo, lo cual indicaria que si tiene ese token, pero si resulta -
                     * que da nulo, entonces quiere decir que no tiene ese token, por lo que se -
                     * mandaria un nulo respectivamente. */
                    if (tokensParametrizados.TokenRefrescado != null)
                    {
                        //Crea la conexión hacia la BD.
                        using var conexionBD = CreateConnection();

                        /* Para ejecutar el procedimiento almacenado. 
                         * 
                         * Esto seria para verificar si ese token refrescado realmente existe -
                         * dentro de la base de datos, esto porque puede suceder que ese "token -
                         * refrescado" no sea uno que el sistema haya creado respectivamente. */
                        var tokenObtenido = await conexionBD.QueryFirstOrDefaultAsync<JwtRefreshEntitie>(
                            "PROCED_ConsultarTokenRefrescado",
                            //Se coloca los parametros:
                            new
                            {
                                Token_Acceso = tokensParametrizados.TokenAcceso,
                                Token_Refrescado = tokensParametrizados.TokenRefrescado
                            },
                            commandType: System.Data.CommandType.StoredProcedure);


                        /* Aqui lo que se hace es validar si el resultado de la variable: token -
                         * es igual a nulo, lo que daria a entender que ese token refrescado -
                         * no existe realmente dentro la base de datos. Por lo que simplemente -
                         * se devolveria un nulo respectivamente. */
                        JwtRefreshEntitie? token = tokenObtenido;
                        if (token == null)
                        {
                            conexionBD.Close();

                            return null;
                        }


                        /* Si pasa aqui, quiere decir que si es un token refrescado legitimo, por lo que -
                         * entonces se verificaria si ese token de refrescado tiene las mismas credenciales -
                         * que se utilizaron para hacer los tokens respectivamente. */
                        conexionBD.Close();

                        return tokenHandler.ValidateToken(tokensParametrizados.TokenRefrescado, new TokenValidationParameters
                        {
                            ValidateIssuer = false,
                            ValidateAudience = false,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(llaveSistema),
                            ClockSkew = TimeSpan.Zero
                        }, out _);
                    }

                    return null;
                }
            }
            catch (Exception error)
            {
                return null;
            }
        }



        /* Este método sirve para obtener la ultima conexión del usuario(a) dentro de la base datos. */
        public async Task<ExtensionInicioSesionEntitie?>? ObtenerUltimaConexion_PorTokenUsuario(JwtRefreshCreateDto tokenParametrizado)
        {
            //Crea la conexión hacia la BD.
            using var conexionBD = CreateConnection();

            try
            {
                //Para ejecutar el procedimiento almacenado.
                var sesionObtenido = await conexionBD.QueryFirstOrDefaultAsync<ExtensionInicioSesionEntitie>(
                    "PROCED_Consultar_SesionUsuario_X_Token",
                    //Se coloca los parametros:
                    new
                    {
                        Token_Acceso = tokenParametrizado.TokenAcceso,
                        Token_Refrescado = tokenParametrizado.TokenRefrescado
                    },
                    commandType: System.Data.CommandType.StoredProcedure);


                /* Aqui lo que se hace es validar si el resultado de la variable: sesion -
                 * es igual a nulo, lo que daria a entender que no existe ese registro -
                 * dentro la base de datos. Por lo que simplemente se devolveria un nulo -
                 * respectivamente. */
                ExtensionInicioSesionEntitie? sesion = sesionObtenido;
                if (sesion == null)
                {
                    //Para cerrar la conexión, esto por temas de buenas prácticas.
                    conexionBD.Close();

                    return null;
                }


                /* Comandos para poder ver el resultado en las variables en un debug:
                 * Debug.WriteLine("Para ver si la conexión sigue activa: " + conexionBD.State);
                 * Debug.WriteLine("Para ver si la conexión se cerro: " + conexionBD.State);
                 * Debug.WriteLine("Para ver si la conexión se cerro: " + conexionBD.State); */

                //Para cerrar la conexión, esto por temas de buenas prácticas.
                conexionBD.Close();

                return sesionObtenido;
            }
            catch (Exception error)
            {
                /* Comandos para poder ver el resultado en las variables en un debug:
                 * Debug.WriteLine("Para ver si la conexión sigue activa: " + conexionBD.State);
                 * Debug.WriteLine("No se pudo realizar correctamente la operación, " +
                    "esto por el siguiente error: " + error); */


                /* Esta validación sirve para evitar un error de tipo: NullException en -
                 * la variable: conexionBD, esto porque puede pasar que la conexión de la BD -
                 * no pueda concretarse, y debido a eso daria un nulo como respuesta, de ahi -
                 * el porque se pone esta validación respectivamente. */
                if (conexionBD != null)
                {
                    //Se cierra la conexión por temas de buenas prácticas.
                    conexionBD.Close();
                }

                //Se coloca el nombre del método en que ocurrio el error.
                string lugarOcurrido = "ObtenerUltimaConexion_PorTokenUsuario";

                //Se manda a registrar el error que acaba de ocurrir en la BD.
                RegistrarError(error, lugarOcurrido);

                return null;
            }
        }



        /* Este método sirve para registrar los errores que podrian suceder durante la ejecución -
         * de los demás métodos respectivamente. */
        private async void RegistrarError(Exception errorParametrizado, string lugarOcurridoParametrizado)
        {
            //Crea la conexión hacia la BD.
            using var nuevaConexionBD = CreateConnection();

            //Se crea una variable de tipo datetime para indicar la fecha en que ocurrio el error.
            DateTime fechaOcurrido = DateTime.Now;

            //Para ejecutar el procedimiento almacenado.
            var registrarError = await nuevaConexionBD.ExecuteAsync("PROCED_CrearRegistroErrores",
                //Se coloca los parametros:
                new
                {
                    Nombre = errorParametrizado.GetType().ToString(),
                    Descripcion = errorParametrizado.Message,
                    Lugar_Ocurrido = lugarOcurridoParametrizado,
                    Fecha_Ocurrido = fechaOcurrido
                },
                commandType: System.Data.CommandType.StoredProcedure);

            /* Comandos para poder ver el resultado en las variables en un debug:
             * Debug.WriteLine("No se pudo realizar correctamente la operación, esto por el siguiente error: " + errorParametrizado);
             * Debug.WriteLine("Para ver si la nueva conexión sigue activa: " + nuevaConexionBD.State);
             * Debug.WriteLine("Para ver si la nueva conexión se cerro: " + nuevaConexionBD.State); */

            //Se cierra la conexión por temas de buenas prácticas.
            nuevaConexionBD.Close();
        }


        //|========================================| FIN DE LA CLASE |========================================|
    }
}
