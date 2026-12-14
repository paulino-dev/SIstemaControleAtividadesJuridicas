// O diálogo do design system (aj-dialogo). showModal() deixa o resto da página inerte e prende o foco na caixa; o
// ::backdrop vela a tela. O Esc fica com o componente: o cancel do navegador é recusado aqui e o keydown do Esc chega ao
// Blazor, que pede para fechar (ou não, com uma ação em curso) e tira o <dialog> da página. Quando o navegador não deixa
// recusar o cancel (o Esc repetido sem outro gesto no meio), ele fecha a caixa sozinho e o mesmo keydown fecha do lado
// do Blazor: o resultado é o mesmo.
const vigiados = new WeakSet();

export function abrir(dialogo) {
    if (!dialogo || !dialogo.isConnected) return;

    if (!vigiados.has(dialogo)) {
        dialogo.addEventListener("cancel", evento => evento.preventDefault());
        vigiados.add(dialogo);
    }
    if (!dialogo.open) dialogo.showModal();

    // O foco vai ao primeiro campo do corpo (os campos ocultos do formulário ficam de fora); sem campo, ao primeiro botão
    // do rodapé.
    const alvo = dialogo.querySelector(".aj-dialogo__corpo :is(input:not([type=hidden]), textarea, select):not(:disabled)")
        ?? dialogo.querySelector(".aj-dialogo__rodape :is(button, a[href]):not(:disabled)");
    alvo?.focus();
}
