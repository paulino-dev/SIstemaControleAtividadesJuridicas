# Constituição da aplicação

Os princípios que valem para todas as telas do sistema de atividades jurídicas. Uma spec, um plano ou um quadro do
canvas que os contrarie precisa registrar o desvio e o motivo dele. Cada princípio leva a data em que o usuário o
declarou.

## 1. Ação simples abre um modal; tela nova só para cadastro amplo

Declarado pelo usuário em 14/12/2026, durante a conferência da issue #7.

- **Ação simples abre um modal sobre a tela atual.** Exemplos: confirmar, pedir um motivo, escolher uma data, mudar a
  situação de um item. A pessoa não perde de vista o que estava vendo e, ao fechar, volta ao mesmo ponto.
- **Tela nova só para cadastro amplo e específico.** Exemplos: criar ou editar uma atividade, um evento, um cliente.
  Isso vale quando o formulário tem muitos campos, seções ou regras próprias e merece endereço próprio.
- **Na dúvida, modal.** Uma ação que hoje tem tela própria e cabe num modal pode virar modal quando a tela for mexida.
- **Como o modal se comporta.** É o componente Diálogo do design system (`aj-dialogo`, em `Components/Layout/Dialogo.razor`).
  - O título é o nome acessível. O foco vai ao primeiro campo ao abrir e fica preso no modal.
  - Esc, "Voltar" e o botão de fechar fecham o modal, e o foco volta ao botão que o abriu.
  - O "voltar" do aparelho ou do navegador fecha só o modal, e a pessoa continua na tela (decisão do usuário de
    14/12/2026). Durante o envio, o voltar não fecha.
  - Um erro ou um conflito aparece dentro do modal, sem apagar o que foi digitado.
  - No celular, o modal ocupa a tela, com os botões no rodapé.
