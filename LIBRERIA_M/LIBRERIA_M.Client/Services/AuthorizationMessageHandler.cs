using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace LIBRERIA_M.Client.Services
{
    /// Se ubica entre los servicios (ClienteService, VentaService, etc.) y la API:
    ///  1. Agrega el encabezado "Authorization: Bearer ..." a cada pedido.
    ///  2. Si la API responde 401, intenta renovar la sesión UNA vez y repite el pedido.
    ///  3. Si no se puede renovar, cierra la sesión y lleva al login.
    public class AuthorizationMessageHandler : DelegatingHandler
    {
        private readonly AuthService _auth;
        private readonly NavigationManager _navigation;

        public AuthorizationMessageHandler(AuthService auth, NavigationManager navigation)
        {
            _auth = auth;
            _navigation = navigation;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Se guarda el contenido en memoria para poder repetir el pedido si hace falta.
            if (request.Content != null)
            {
                await request.Content.LoadIntoBufferAsync();
            }

            var token = await _auth.ObtenerTokenValidoAsync();

            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var respuesta = await base.SendAsync(request, cancellationToken);

            if (respuesta.StatusCode != HttpStatusCode.Unauthorized)
            {
                return respuesta;
            }

            // La API respondió 401: se intenta renovar la sesión una sola vez.
            if (await _auth.RenovarSesionAsync() && !string.IsNullOrEmpty(_auth.AccessToken))
            {
                respuesta.Dispose();

                using var repeticion = Clonar(request);
                repeticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _auth.AccessToken);

                respuesta = await base.SendAsync(repeticion, cancellationToken);
            }

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                _auth.CerrarSesionLocal();
                _navigation.NavigateTo("login", replace: true);
            }

            return respuesta;
        }

        /// Un HttpRequestMessage no se puede enviar dos veces: se arma una copia.
        private static HttpRequestMessage Clonar(HttpRequestMessage original)
        {
            var copia = new HttpRequestMessage(original.Method, original.RequestUri)
            {
                Content = original.Content,
                Version = original.Version
            };

            foreach (var encabezado in original.Headers)
            {
                copia.Headers.TryAddWithoutValidation(encabezado.Key, encabezado.Value);
            }

            return copia;
        }
    }
}
