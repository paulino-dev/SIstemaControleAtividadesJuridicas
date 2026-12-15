# Licenças de terceiros

Dependências de terceiros que têm condição de uso. As demais são as do .NET e do ecossistema Microsoft.

## QuestPDF (geração de PDF)

- **Licença:** Community.
- **Autodeclaração:** o escritório (Araújo Advocacia) e quem desenvolve o sistema têm receita bruta anual abaixo de
  US$ 1 milhão, o limite da licença Community.
- **Data da declaração:** 14/12/2026.
- **Fonte:** https://www.questpdf.com/license/community.html
- **Revisão:** se um dos dois passar do limite, a licença precisa ser revista antes da próxima versão.
- A licença é declarada no código, em `GeradorDePdf` (`QuestPDF.Settings.License = LicenseType.Community`).

## ClosedXML (geração de Excel)

- **Licença:** MIT.

## Fontes Hanken Grotesk e Newsreader (embutidas nos relatórios)

- **Licença:** SIL Open Font License 1.1.
- **Onde:** `src/AtividadesJuridicas.Infrastructure/Relatorios/Fontes/`, com o texto da licença de cada família ao
  lado dos arquivos (`OFL-HankenGrotesk.txt` e `OFL-Newsreader.txt`).
- **Origem:** os TTF estáticos do subconjunto latino, pelo CDN do Fontsource; as licenças, do repositório
  `google/fonts`.

## PdfPig (só nos testes)

- **Licença:** Apache 2.0.
- Usada só em `tests/AtividadesJuridicas.IntegrationTests`, para ler o texto dos PDFs gerados. Não vai para a
  aplicação publicada.
