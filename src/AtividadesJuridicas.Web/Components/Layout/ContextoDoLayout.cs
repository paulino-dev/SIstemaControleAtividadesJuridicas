using Microsoft.AspNetCore.Components;

namespace AtividadesJuridicas.Web.Components.Layout;

/// <summary>
/// O que o layout entrega às telas: as iniciais do usuário, para o avatar da barra superior, o comando de exibir o menu
/// e o de abrir Minha senha em diálogo (o avatar da barra da tela; o foco volta a ele ao fechar).
/// </summary>
public sealed record ContextoDoLayout(string Iniciais, EventCallback AlternarMenu, EventCallback AbrirMinhaSenha);
