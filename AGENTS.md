# AGENTS.md — ERMO

## Política de trabalho (economia de tokens)

- Faça a menor mudança que atende ao pedido. Não refatore, não reorganize código adjacente e não crie arquivos extras sem necessidade.
- **Não rode validações, testes, builds, Play Mode, batchmode, importação de assets ou capturas por conta própria.** Só execute quando o usuário pedir explicitamente ("teste", "valide", "rode", "gere o build").
- Se uma verificação for realmente necessária, explique qual comando pretende rodar e peça confirmação antes.
- Verifique por leitura direcionada (`grep`, trechos de arquivo) em vez de abrir arquivos grandes inteiros. Não releia arquivos ou repita `git status/diff/log` já consultados na sessão.
- Não crie testes, validadores, relatórios, logs, screenshots ou documentação sem pedido.
- Quando o usuário pedir uma validação, rode **uma vez** o caminho mais barato que responde à pergunta. Não repita ciclos "edita → valida → corrige" sem necessidade.

## Validação neste projeto

As seções **Testes/Validação** em `docs/` descrevem ferramentas manuais. Elas **não** são checklist obrigatório de toda alteração:

- `Ermo → Validate ...`, `ErmoPlayModeValidation.RunBatch`, `testar_atacarejo.bat` e validações em `Assets/Ermo/Editor/*Validation.cs` são sob demanda.
- Para mudanças em C#, só compile/verifique se o usuário pedir ou se houver erro evidente; use o caminho mais rápido disponível.
- `CONCEPT.md` é documento criativo, não instrução de engenharia.

## Contexto do projeto

- Unity 6 + URP, C# em `Assets/Ermo/Scripts`; ferramentas de editor em `Assets/Ermo/Editor`.
- `docs/` documenta sistemas e ferramentas manuais; `README.md` é visão geral.
- Não editar `Library/`, `Temp/`, `Logs/`, `UserSettings/` nem `ProjectSettings/` sem pedido.
- Preserve alterações não commitadas do usuário.
