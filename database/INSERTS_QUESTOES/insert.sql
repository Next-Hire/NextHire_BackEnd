-- ═══════════════════════════════════════════════════════════════════════════
-- NextHire — Complemento de Seed para testar o Painel de Processo Seletivo
-- Pode ser executado diretamente após o nexthire_database_insert.sql
-- (Idempotente: usa ON CONFLICT para não duplicar registros existentes)
-- ═══════════════════════════════════════════════════════════════════════════

BEGIN;

-- ─── 1. QUESTÕES OBJETIVAS DE SOFT SKILLS E SITUAÇÃO NA VAGA 1 ─────────────
-- No seed original, a Vaga 1 só tinha questões técnicas objetivas (1, 2, 3)
-- e 1 comportamental dissertativa (5). Adicionando objetivas de Soft Skills
-- e Situação para preencher todas as colunas de percentual na tela.
INSERT INTO questao (questao_id, texto_questao, classsificacao_questao, tipo_questao, vaga_id) VALUES
(7, 'Ao identificar um bloqueio técnico que pode atrasar a sprint, qual a melhor postura?', 'comportamental', 'unica_escolha', 1),
(8, 'Feedbacks construtivos entre pares ajudam a melhorar a qualidade das entregas da equipe.', 'comportamental', 'verdadeiro_falso', 1),
(9, 'Um endpoint em produção começou a retornar erro 500 após um deploy. Como você age primeiro?', 'situacional', 'unica_escolha', 1),
(10, 'Quais ações devem ser tomadas ao detectar uma possível falha de segurança na API?', 'situacional', 'multipla_escolha', 1)
ON CONFLICT (questao_id) DO NOTHING;

-- ─── 2. ALTERNATIVAS DAS NOVAS QUESTÕES ────────────────────────────────────
INSERT INTO alternativa (alternativa_id, texto_alternativa, alternativa_correta, questao_id) VALUES
-- Questão 7 (Comportamental - Única Escolha)
(13, 'Comunicar o bloqueio imediatamente, propor alternativas e realinhar prazos', TRUE, 7),
(14, 'Esperar até o dia da entrega para avisar o gestor', FALSE, 7),
(15, 'Ignorar o problema e focar apenas nas tarefas mais fáceis', FALSE, 7),
-- Questão 8 (Comportamental - Verdadeiro ou Falso)
(16, 'Verdadeiro', TRUE, 8),
(17, 'Falso', FALSE, 8),
-- Questão 9 (Situacional - Única Escolha)
(18, 'Analisar os logs de erro, isolar a causa e aplicar rollback ou hotfix validado', TRUE, 9),
(19, 'Reiniciar o servidor repetidamente sem verificar os logs', FALSE, 9),
(20, 'Desativar o monitoramento para parar os alertas', FALSE, 9),
-- Questão 10 (Situacional - Múltipla Escolha)
(21, 'Isolar o serviço ou endpoint afetado', TRUE, 10),
(22, 'Notificar o time de segurança e a liderança técnica', TRUE, 10),
(23, 'Registrar evidências e logs para análise de causa raiz', TRUE, 10),
(24, 'Apagar os logs de acesso para liberar espaço em disco', FALSE, 10)
ON CONFLICT (alternativa_id) DO NOTHING;

-- ─── 3. RESPOSTAS DOS CANDIDATOS NA VAGA 1 (HARD, SOFT E SITUAÇÃO) ──────────
-- Candidato 5 (Ana Beatriz): 100% Hard (3/3), 100% Soft (2/2), 100% Situação (2/2)
INSERT INTO candidato_questao (questao_id, candidato_id, reposta_questao) VALUES
(7, 5, '{"resposta": "Comunicar o bloqueio imediatamente, propor alternativas e realinhar prazos"}'::JSONB),
(8, 5, '{"resposta": true}'::JSONB),
(9, 5, '{"resposta": "Analisar os logs de erro, isolar a causa e aplicar rollback ou hotfix validado"}'::JSONB),
(10, 5, '{"respostas": ["Isolar o serviço ou endpoint afetado", "Notificar o time de segurança e a liderança técnica", "Registrar evidências e logs para análise de causa raiz"]}'::JSONB),

-- Candidato 6 (Bruno Martins): 67% Hard (2/3), 100% Soft (2/2), 50% Situação (1/2)
(1, 6, '{"resposta": true}'::JSONB),
(2, 6, '{"resposta": "Entity Framework Core"}'::JSONB),
(3, 6, '{"respostas": ["Utilizar códigos de status HTTP adequados", "Documentar os endpoints"]}'::JSONB),
(7, 6, '{"resposta": "Comunicar o bloqueio imediatamente, propor alternativas e realinhar prazos"}'::JSONB),
(8, 6, '{"resposta": "Verdadeiro"}'::JSONB),
(9, 6, '{"resposta": "Analisar os logs de erro, isolar a causa e aplicar rollback ou hotfix validado"}'::JSONB),
(10, 6, '{"respostas": ["Isolar o serviço ou endpoint afetado"]}'::JSONB),

-- Candidato 7 (Carla Oliveira): 33% Hard (1/3), 50% Soft (1/2), 100% Situação (2/2)
(1, 7, '{"resposta": true}'::JSONB),
(2, 7, '{"resposta": "Visual Studio Code"}'::JSONB),
(3, 7, '{"respostas": ["Ignorar autenticação e autorização"]}'::JSONB),
(7, 7, '{"resposta": "Comunicar o bloqueio imediatamente, propor alternativas e realinhar prazos"}'::JSONB),
(8, 7, '{"resposta": false}'::JSONB),
(9, 7, '{"resposta": "Analisar os logs de erro, isolar a causa e aplicar rollback ou hotfix validado"}'::JSONB),
(10, 7, '{"respostas": ["Isolar o serviço ou endpoint afetado", "Notificar o time de segurança e a liderança técnica", "Registrar evidências e logs para análise de causa raiz"]}'::JSONB),

-- Candidato 8 (Diego Santos): 0% Hard (0/3), 50% Soft (1/2), 0% Situação (0/2)
(1, 8, '{"resposta": false}'::JSONB),
(2, 8, '{"resposta": "Photoshop"}'::JSONB),
(3, 8, '{"respostas": ["Ignorar autenticação e autorização"]}'::JSONB),
(7, 8, '{"resposta": "Esperar até o dia da entrega para avisar o gestor"}'::JSONB),
(8, 8, '{"resposta": true}'::JSONB),
(9, 8, '{"resposta": "Reiniciar o servidor repetidamente sem verificar os logs"}'::JSONB),
(10, 8, '{"respostas": ["Apagar os logs de acesso para liberar espaço em disco"]}'::JSONB),

-- Candidato 10 (Kaue Candidato): 67% Hard (2/3), Soft NULL (não respondeu), 50% Situação (1/2)
(1, 10, '{"resposta": true}'::JSONB),
(2, 10, '{"resposta": "Entity Framework Core"}'::JSONB),
(3, 10, '{"respostas": ["Validar os dados recebidos"]}'::JSONB),
(9, 10, '{"resposta": "Analisar os logs de erro, isolar a causa e aplicar rollback ou hotfix validado"}'::JSONB),
(10, 10, '{"respostas": ["Isolar o serviço ou endpoint afetado"]}'::JSONB)
ON CONFLICT (questao_id, candidato_id) DO UPDATE
SET reposta_questao = EXCLUDED.reposta_questao;

-- ─── 4. INSCRIÇÕES NO PROCESSO SELETIVO 1 (TODOS OS CENÁRIOS DE PROGRESSO) ─
-- Já existem no seed: (1, 5, 'avanca'), (1, 7, 'considera'), (1, 8, 'nao_avanca').
-- Adicionando candidatos 6, 10 e 11 para cobrir todos os status de progresso:
INSERT INTO candidato_processo_seletivo (processo_seletivo_id, candidato_id, status_relacao) VALUES
(1, 6, 'avanca'),     -- Sem entrevista no PS 1 -> Progresso: "Aprovado"
(1, 10, 'considera'), -- Respondeu questões, sem IA/entrevista -> Progresso: "Teste Técnico"
(1, 11, 'considera')  -- Apenas inscrito -> Progresso: "Inscrito"
ON CONFLICT (processo_seletivo_id, candidato_id) DO UPDATE
SET status_relacao = EXCLUDED.status_relacao;

-- ─── 5. AVALIAÇÕES DO NEXT AGENT (ESTAVA VAZIA NO SEED ORIGINAL) ────────────
INSERT INTO avaliacao_agente
(avaliacao_id, nota_geral, comentario_respostas, comentario_curriculo, data_avaliacao, vaga_id, candidato_id)
VALUES
(
    1,
    94,
    'Excelente domínio técnico em C#, .NET e boas práticas de APIs REST. Respostas comportamentais e situacionais muito alinhadas com a senioridade esperada.',
    'Currículo sólido com experiência prática em desenvolvimento backend e full stack utilizando exatamente a stack exigida pela vaga.',
    '2026-11-05 14:20:00',
    1,
    5
),
(
    2,
    85,
    'Bom desempenho geral no questionário, com destaque para postura colaborativa e comunicação. Pequena lacuna em uma questão de múltipla escolha.',
    'Experiência consistente com SQL e análise de dados, demonstrando facilidade para lidar com regras de negócio complexas.',
    '2026-11-05 15:10:00',
    1,
    6
),
(
    3,
    78,
    'Ótima tomada de decisão em cenários críticos de produção, porém apresentou pontos a desenvolver nos fundamentos específicos de Entity Framework Core.',
    'Histórico relevante em desenvolvimento de sistemas web e integrações, com boa base em C# e JavaScript.',
    '2026-11-06 09:45:00',
    1,
    7
),
(
    4,
    52,
    'Baixo índice de acerto nas questões técnicas e situacionais exigidas para o perfil backend pleno.',
    'Currículo mais voltado para desenvolvimento frontend (React/JavaScript), com pouca vivência em APIs .NET e PostgreSQL.',
    '2026-11-06 11:00:00',
    1,
    8
),
(
    5,
    91,
    'Resposta dissertativa detalhada sobre otimização de consultas SQL, planos de execução e uso de índices.',
    'Perfil altamente aderente à vaga de Analista de Dados Pleno, com domínio de Python, SQL e Power BI.',
    '2026-11-06 16:30:00',
    2,
    6
)
ON CONFLICT (vaga_id, candidato_id) DO UPDATE
SET nota_geral = EXCLUDED.nota_geral,
    comentario_respostas = EXCLUDED.comentario_respostas,
    comentario_curriculo = EXCLUDED.comentario_curriculo,
    data_avaliacao = EXCLUDED.data_avaliacao;

-- ─── 6. ANOTAÇÕES ADICIONAIS DOS GESTORES ───────────────────────────────────
INSERT INTO anotacao (anotacao_id, conteudo, candidato_id, gestor_id) VALUES
(4, 'Destaque na entrevista técnica: explicou muito bem arquitetura limpa e transações no PostgreSQL.', 5, 20),
(5, 'Aprovado para proposta. Perfil muito aderente ao time de plataformas.', 6, 20),
(6, 'Avaliar possibilidade de alocação em squad híbrida caso não avance para Backend Pleno.', 7, 3)
ON CONFLICT (anotacao_id) DO NOTHING;

-- ─── 7. ATUALIZAÇÃO DAS SEQUÊNCIAS SERIAL ──────────────────────────────────
SELECT setval(pg_get_serial_sequence('questao', 'questao_id'), COALESCE((SELECT MAX(questao_id) FROM questao), 0) + 1, FALSE);
SELECT setval(pg_get_serial_sequence('alternativa', 'alternativa_id'), COALESCE((SELECT MAX(alternativa_id) FROM alternativa), 0) + 1, FALSE);
SELECT setval(pg_get_serial_sequence('avaliacao_agente', 'avaliacao_id'), COALESCE((SELECT MAX(avaliacao_id) FROM avaliacao_agente), 0) + 1, FALSE);
SELECT setval(pg_get_serial_sequence('anotacao', 'anotacao_id'), COALESCE((SELECT MAX(anotacao_id) FROM anotacao), 0) + 1, FALSE);

COMMIT;