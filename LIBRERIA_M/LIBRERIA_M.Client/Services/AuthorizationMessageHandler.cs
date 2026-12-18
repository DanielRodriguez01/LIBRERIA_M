using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace LIBRERIA_M.Client.Services
{
   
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
