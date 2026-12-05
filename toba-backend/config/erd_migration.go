package config

import (
	"crypto/sha256"
	"fmt"
	"log"

	"gorm.io/gorm"
)

// migrateDatabase runs before the API and optional seed. The transaction owns
// all DDL, backfills, validation, and the version marker; a failure rolls back
// the complete migration. The advisory lock serializes new-version startups.
func migrateDatabase(db *gorm.DB) error {
	applied := false
	err := db.Transaction(func(tx *gorm.DB) error {
		for _, statement := range []string{
			"SET LOCAL search_path TO public, pg_catalog",
			"SET LOCAL lock_timeout = '10s'",
			"SET LOCAL statement_timeout = '15min'",
			"SELECT pg_advisory_xact_lock(21571304, 1)",
		} {
			if err := tx.Exec(statement).Error; err != nil {
				return fmt.Errorf("migration setup: %w", err)
			}
		}

		if err := autoMigrate(tx); err != nil {
			return fmt.Errorf("GORM AutoMigrate: %w", err)
		}

		// Use a comment on the migration-owned CHECK constraint as a durable
		// per-database version marker. No schema_migrations table is needed.
		marker := fmt.Sprintf("TOBA ERD v1 sha256:%x", sha256.Sum256([]byte(erdUpgradeSQL)))
		var installed bool
		if err := tx.Raw(`SELECT EXISTS (
            SELECT 1 FROM pg_constraint c
            WHERE c.conrelid = 'public.quiz_sessions'::regclass
              AND c.conname = 'toba_erd_quiz_target'
              AND c.contype = 'c' AND c.convalidated
              AND obj_description(c.oid, 'pg_constraint') = ?
        )`, marker).Scan(&installed).Error; err != nil {
			return fmt.Errorf("check ERD migration version: %w", err)
		}
		if installed {
			return nil
		}

		// The SQL is a trusted static string with no bind parameters. pgx uses
		// the simple query protocol for Exec without parameters, allowing the
		// complete multi-statement script (including dollar-quoted PL/pgSQL)
		// to execute on this transaction's single connection.
		if err := tx.Exec(erdUpgradeSQL).Error; err != nil {
			return fmt.Errorf("ERD migration v1: %w", err)
		}
		// marker is generated solely from a fixed prefix and a hex digest.
		if err := tx.Exec("COMMENT ON CONSTRAINT toba_erd_quiz_target ON public.quiz_sessions IS '" + marker + "'").Error; err != nil {
			return fmt.Errorf("save ERD migration version: %w", err)
		}
		applied = true
		return nil
	})
	if err != nil {
		return err
	}
	if applied {
		log.Println("✅ Migrasi ERD v1 berhasil diterapkan")
	} else {
		log.Println("✅ Migrasi ERD v1 sudah diterapkan; dilewati")
	}
	return nil
}

// SQL from PROJECT_TOBA_ERD_Final.zip, 01_erd_upgrade.sql. Transaction control
// is owned by migrateDatabase, not by this script. The original verification
// queries are optional and do not mutate the schema.
const erdUpgradeSQL = `
-- Fail early instead of auto-deleting duplicates or fabricating data.
DO $$
DECLARE preflight_row record;
BEGIN
  FOR preflight_row IN
SELECT 'players.character_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM players x LEFT JOIN characters p ON p.id=x.character_id WHERE (x.character_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'players.title_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM players x LEFT JOIN titles p ON p.id=x.title_id WHERE (x.title_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_sessions.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_sessions x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'admin_sessions.admin_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM admin_sessions x LEFT JOIN admins p ON p.id=x.admin_id WHERE (x.admin_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'location_facts.location_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM location_facts x LEFT JOIN locations p ON p.id=x.location_id WHERE (x.location_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'location_questions.location_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM location_questions x LEFT JOIN locations p ON p.id=x.location_id WHERE (x.location_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'location_question_options.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM location_question_options x LEFT JOIN location_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_location_progresses.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_location_progresses x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_location_progresses.location_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_location_progresses x LEFT JOIN locations p ON p.id=x.location_id WHERE (x.location_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'trivia_questions.category_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM trivia_questions x LEFT JOIN trivia_categories p ON p.id=x.category_id WHERE (x.category_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'trivia_question_options.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM trivia_question_options x LEFT JOIN trivia_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_trivia_histories.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_trivia_histories x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_trivia_histories.category_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_trivia_histories x LEFT JOIN trivia_categories p ON p.id=x.category_id WHERE (x.category_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_trivia_answers.history_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_trivia_answers x LEFT JOIN player_trivia_histories p ON p.id=x.history_id WHERE (x.history_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_trivia_answers.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_trivia_answers x LEFT JOIN trivia_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_question_options.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_question_options x LEFT JOIN battle_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_rooms.host_player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_rooms x LEFT JOIN players p ON p.id=x.host_player_id WHERE (x.host_player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_rooms.guest_player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_rooms x LEFT JOIN players p ON p.id=x.guest_player_id WHERE (x.guest_player_id IS NOT NULL AND p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_rooms.winner_player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_rooms x LEFT JOIN players p ON p.id=x.winner_player_id WHERE (x.winner_player_id IS NOT NULL AND p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_room_questions.room_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_room_questions x LEFT JOIN battle_rooms p ON p.id=x.room_id WHERE (x.room_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_room_questions.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_room_questions x LEFT JOIN battle_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_answers.room_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_answers x LEFT JOIN battle_rooms p ON p.id=x.room_id WHERE (x.room_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_answers.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_answers x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'battle_answers.question_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM battle_answers x LEFT JOIN battle_questions p ON p.id=x.question_id WHERE (x.question_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'gallery_cards.location_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM gallery_cards x LEFT JOIN locations p ON p.id=x.location_id WHERE (x.location_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_gallery_cards.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_gallery_cards x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_gallery_cards.gallery_card_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_gallery_cards x LEFT JOIN gallery_cards p ON p.id=x.gallery_card_id WHERE (x.gallery_card_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_achievements.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_achievements x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_achievements.achievement_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_achievements x LEFT JOIN achievements p ON p.id=x.achievement_id WHERE (x.achievement_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_challenge_progresses.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_challenge_progresses x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'player_challenge_progresses.challenge_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM player_challenge_progresses x LEFT JOIN weekly_challenges p ON p.id=x.challenge_id WHERE (x.challenge_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'weekly_challenge_sessions.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM weekly_challenge_sessions x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'weekly_challenge_sessions.challenge_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM weekly_challenge_sessions x LEFT JOIN weekly_challenges p ON p.id=x.challenge_id WHERE (x.challenge_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'quiz_sessions.player_id: missing parent or mandatory NULL' AS check_name, (SELECT count(*) FROM quiz_sessions x LEFT JOIN players p ON p.id=x.player_id WHERE (x.player_id IS NULL OR p.id IS NULL)) AS issue_count
UNION ALL
SELECT 'players(username): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT username FROM players GROUP BY username HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'players(user_code): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT user_code FROM players GROUP BY user_code HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_sessions(token): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT token FROM player_sessions GROUP BY token HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_location_progresses(player_id,location_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT player_id,location_id FROM player_location_progresses GROUP BY player_id,location_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_gallery_cards(player_id,gallery_card_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT player_id,gallery_card_id FROM player_gallery_cards GROUP BY player_id,gallery_card_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_achievements(player_id,achievement_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT player_id,achievement_id FROM player_achievements GROUP BY player_id,achievement_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_challenge_progresses(player_id,challenge_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT player_id,challenge_id FROM player_challenge_progresses GROUP BY player_id,challenge_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'player_trivia_answers(history_id,question_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT history_id,question_id FROM player_trivia_answers GROUP BY history_id,question_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'battle_rooms(room_code): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT room_code FROM battle_rooms GROUP BY room_code HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'battle_room_questions(room_id,question_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT room_id,question_id FROM battle_room_questions GROUP BY room_id,question_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'battle_room_questions(room_id,question_order): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT room_id,question_order FROM battle_room_questions GROUP BY room_id,question_order HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'battle_answers(room_id,player_id,question_id): duplicate groups' AS check_name, (SELECT count(*) FROM (SELECT room_id,player_id,question_id FROM battle_answers GROUP BY room_id,player_id,question_id HAVING count(*)>1) d) AS issue_count
UNION ALL
SELECT 'players.username: NULL or blank' AS check_name, (SELECT count(*) FROM players WHERE username IS NULL OR btrim(username)='') AS issue_count
UNION ALL
SELECT 'players.user_code: NULL or blank' AS check_name, (SELECT count(*) FROM players WHERE user_code IS NULL OR btrim(user_code)='') AS issue_count
UNION ALL
SELECT 'player_sessions.token: NULL or blank' AS check_name, (SELECT count(*) FROM player_sessions WHERE token IS NULL OR btrim(token)='') AS issue_count
UNION ALL
SELECT 'battle_rooms.room_code: NULL or blank' AS check_name, (SELECT count(*) FROM battle_rooms WHERE room_code IS NULL OR btrim(room_code)='') AS issue_count
UNION ALL
SELECT 'quiz_sessions: invalid logical target' AS check_name, (SELECT count(*) FROM quiz_sessions q WHERE q.target_id IS NULL OR q.game_mode IS NULL OR q.game_mode NOT IN ('LOCATION','TRIVIA') OR (q.game_mode='LOCATION' AND NOT EXISTS (SELECT 1 FROM locations l WHERE l.id=q.target_id)) OR (q.game_mode='TRIVIA' AND NOT EXISTS (SELECT 1 FROM trivia_categories c WHERE c.id=q.target_id))) AS issue_count
UNION ALL
SELECT 'player_trivia_answers: invalid selected option' AS check_name, (SELECT count(*) FROM player_trivia_answers a WHERE a.selected_option_id IS NOT NULL AND a.selected_option_id<>0 AND NOT EXISTS (SELECT 1 FROM trivia_question_options o WHERE o.id=a.selected_option_id AND o.question_id=a.question_id)) AS issue_count
UNION ALL
SELECT 'battle_answers: invalid selected option' AS check_name, (SELECT count(*) FROM battle_answers a WHERE a.selected_option_id IS NOT NULL AND a.selected_option_id<>0 AND NOT EXISTS (SELECT 1 FROM battle_question_options o WHERE o.id=a.selected_option_id AND o.question_id=a.question_id)) AS issue_count
UNION ALL
SELECT 'battle_answers: question not assigned to room' AS check_name, (SELECT count(*) FROM battle_answers a WHERE NOT EXISTS (SELECT 1 FROM battle_room_questions q WHERE q.room_id=a.room_id AND q.question_id=a.question_id)) AS issue_count
UNION ALL
SELECT 'battle_answers: player not participant' AS check_name, (SELECT count(*) FROM battle_answers a JOIN battle_rooms br ON br.id=a.room_id WHERE a.player_id IS DISTINCT FROM br.host_player_id AND a.player_id IS DISTINCT FROM br.guest_player_id) AS issue_count
UNION ALL
SELECT 'battle_rooms: invalid guest or winner' AS check_name, (SELECT count(*) FROM battle_rooms WHERE guest_player_id=host_player_id OR (winner_player_id IS NOT NULL AND winner_player_id IS DISTINCT FROM host_player_id AND winner_player_id IS DISTINCT FROM guest_player_id)) AS issue_count
UNION ALL
SELECT 'player_trivia_answers: correct answer with no option' AS check_name, (SELECT count(*) FROM player_trivia_answers WHERE COALESCE(selected_option_id,0)=0 AND is_correct IS TRUE) AS issue_count
UNION ALL
SELECT 'battle_answers: correct answer with no option' AS check_name, (SELECT count(*) FROM battle_answers WHERE COALESCE(selected_option_id,0)=0 AND is_correct IS TRUE) AS issue_count
UNION ALL
SELECT 'battle_room_questions: NULL question order' AS check_name, (SELECT count(*) FROM battle_room_questions WHERE question_order IS NULL) AS issue_count
  LOOP
    IF preflight_row.issue_count > 0 THEN RAISE EXCEPTION 'Preflight failed: % (% rows/groups)', preflight_row.check_name, preflight_row.issue_count; END IF;
  END LOOP;
END $$;

-- Nullable attribution preserves seed and older records without inventing an admin.
ALTER TABLE locations ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE locations ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE location_questions ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE location_questions ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE trivia_categories ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE trivia_categories ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE trivia_questions ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE trivia_questions ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE battle_questions ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE battle_questions ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE gallery_cards ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE gallery_cards ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE achievements ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE achievements ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE weekly_challenges ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE weekly_challenges ADD COLUMN IF NOT EXISTS updated_by bigint;
ALTER TABLE location_facts ADD COLUMN IF NOT EXISTS created_by bigint;
ALTER TABLE game_settings ADD COLUMN IF NOT EXISTS updated_by bigint;

ALTER TABLE quiz_sessions ADD COLUMN IF NOT EXISTS location_id bigint;
ALTER TABLE quiz_sessions ADD COLUMN IF NOT EXISTS category_id bigint;
ALTER TABLE player_trivia_histories ADD COLUMN IF NOT EXISTS quiz_session_id bigint;
ALTER TABLE player_challenge_progresses ADD COLUMN IF NOT EXISTS challenge_session_id bigint;

-- Keep target_id as a compatibility column (dual-write by the new Go code).
UPDATE quiz_sessions SET location_id=target_id, category_id=NULL WHERE game_mode='LOCATION' AND (location_id IS DISTINCT FROM target_id OR category_id IS NOT NULL);
UPDATE quiz_sessions SET category_id=target_id, location_id=NULL WHERE game_mode='TRIVIA' AND (category_id IS DISTINCT FROM target_id OR location_id IS NOT NULL);

-- Preserve wire convention 0; persist a real SQL NULL for unanswered questions.
ALTER TABLE player_trivia_answers ALTER COLUMN selected_option_id DROP NOT NULL;
ALTER TABLE battle_answers ALTER COLUMN selected_option_id DROP NOT NULL;
UPDATE player_trivia_answers SET selected_option_id=NULL WHERE selected_option_id=0;
UPDATE battle_answers SET selected_option_id=NULL WHERE selected_option_id=0;

-- Link legacy Trivia only when server result explicitly identifies history and owner/target match.
-- Invalid JSON fails the transaction instead of silently inventing a link.
WITH candidates AS (
    SELECT h.id AS history_id, min(q.id) AS session_id
    FROM player_trivia_histories h JOIN quiz_sessions q
       ON q.player_id=h.player_id AND q.category_id=h.category_id
      AND q.game_mode='TRIVIA' AND q.status='COMPLETED'
    WHERE (NULLIF(btrim(q.result_json),'')::jsonb ->> 'history_id')=h.id::text
    GROUP BY h.id HAVING count(*)=1
)
UPDATE player_trivia_histories h SET quiz_session_id=c.session_id FROM candidates c
WHERE h.id=c.history_id AND h.quiz_session_id IS NULL;

-- The original service writes identical completed_at values to session and progress.
-- Link only unique exact matches; no guessing based on nearest timestamps.
WITH candidates AS (
    SELECT p.id AS progress_id, min(s.id) AS session_id
    FROM player_challenge_progresses p JOIN weekly_challenge_sessions s
      ON s.player_id=p.player_id AND s.challenge_id=p.challenge_id AND s.completed_at=p.completed_at
    WHERE p.is_completed IS TRUE AND p.score_validated IS TRUE AND p.completed_at IS NOT NULL
    GROUP BY p.id HAVING count(*)=1
)
UPDATE player_challenge_progresses p SET challenge_session_id=c.session_id FROM candidates c
WHERE p.id=c.progress_id AND p.challenge_session_id IS NULL;

-- Mandatory parent references as in the logical ERD.
ALTER TABLE players ALTER COLUMN character_id SET NOT NULL;
ALTER TABLE players ALTER COLUMN title_id SET NOT NULL;
ALTER TABLE player_sessions ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE admin_sessions ALTER COLUMN admin_id SET NOT NULL;
ALTER TABLE location_facts ALTER COLUMN location_id SET NOT NULL;
ALTER TABLE location_questions ALTER COLUMN location_id SET NOT NULL;
ALTER TABLE location_question_options ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE player_location_progresses ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE player_location_progresses ALTER COLUMN location_id SET NOT NULL;
ALTER TABLE trivia_questions ALTER COLUMN category_id SET NOT NULL;
ALTER TABLE trivia_question_options ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE player_trivia_histories ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE player_trivia_histories ALTER COLUMN category_id SET NOT NULL;
ALTER TABLE player_trivia_answers ALTER COLUMN history_id SET NOT NULL;
ALTER TABLE player_trivia_answers ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE battle_question_options ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE battle_rooms ALTER COLUMN host_player_id SET NOT NULL;
ALTER TABLE battle_room_questions ALTER COLUMN room_id SET NOT NULL;
ALTER TABLE battle_room_questions ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE battle_answers ALTER COLUMN room_id SET NOT NULL;
ALTER TABLE battle_answers ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE battle_answers ALTER COLUMN question_id SET NOT NULL;
ALTER TABLE gallery_cards ALTER COLUMN location_id SET NOT NULL;
ALTER TABLE player_gallery_cards ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE player_gallery_cards ALTER COLUMN gallery_card_id SET NOT NULL;
ALTER TABLE player_achievements ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE player_achievements ALTER COLUMN achievement_id SET NOT NULL;
ALTER TABLE player_challenge_progresses ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE player_challenge_progresses ALTER COLUMN challenge_id SET NOT NULL;
ALTER TABLE weekly_challenge_sessions ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE weekly_challenge_sessions ALTER COLUMN challenge_id SET NOT NULL;
ALTER TABLE quiz_sessions ALTER COLUMN player_id SET NOT NULL;
ALTER TABLE players ALTER COLUMN username SET NOT NULL;
ALTER TABLE players ALTER COLUMN user_code SET NOT NULL;
ALTER TABLE player_sessions ALTER COLUMN token SET NOT NULL;
ALTER TABLE battle_rooms ALTER COLUMN room_code SET NOT NULL;
ALTER TABLE battle_room_questions ALTER COLUMN question_order SET NOT NULL;
ALTER TABLE quiz_sessions ALTER COLUMN game_mode SET NOT NULL;
ALTER TABLE quiz_sessions ALTER COLUMN target_id SET NOT NULL;

-- Unique indexes enforce cardinality; PostgreSQL permits many NULL legacy session IDs.
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_01 ON players (username);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_02 ON players (user_code);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_03 ON player_sessions (token);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_04 ON player_location_progresses (player_id,location_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_05 ON player_gallery_cards (player_id,gallery_card_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_06 ON player_achievements (player_id,achievement_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_07 ON player_challenge_progresses (player_id,challenge_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_08 ON player_trivia_answers (history_id,question_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_09 ON battle_rooms (room_code);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_10 ON battle_room_questions (room_id,question_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_11 ON battle_room_questions (room_id,question_order);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_12 ON battle_answers (room_id,player_id,question_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_13 ON player_trivia_histories (quiz_session_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_14 ON player_challenge_progresses (challenge_session_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_15 ON trivia_question_options (id,question_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_16 ON battle_question_options (id,question_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_17 ON quiz_sessions (id,player_id,category_id);
CREATE UNIQUE INDEX IF NOT EXISTS toba_erd_u_18 ON weekly_challenge_sessions (id,player_id,challenge_id);

-- Keep constraints explicitly named. Existing FK with incompatible delete behavior
-- is reported rather than overwritten automatically.
CREATE OR REPLACE FUNCTION pg_temp.toba_ensure_fk(
  child_name text, child_cols text[], parent_name text, parent_cols text[], fk_name text
) RETURNS void LANGUAGE plpgsql AS $$
DECLARE child_oid regclass := child_name::regclass; parent_oid regclass := parent_name::regclass;
        ck smallint[]; pk smallint[]; existing record; child_list text; parent_list text;
BEGIN
  SELECT array_agg(a.attnum ORDER BY u.ord), string_agg(quote_ident(u.col), ', ' ORDER BY u.ord)
    INTO ck,child_list FROM unnest(child_cols) WITH ORDINALITY u(col,ord)
    JOIN pg_attribute a ON a.attrelid=child_oid AND a.attname=u.col AND NOT a.attisdropped;
  SELECT array_agg(a.attnum ORDER BY u.ord), string_agg(quote_ident(u.col), ', ' ORDER BY u.ord)
    INTO pk,parent_list FROM unnest(parent_cols) WITH ORDINALITY u(col,ord)
    JOIN pg_attribute a ON a.attrelid=parent_oid AND a.attname=u.col AND NOT a.attisdropped;
  IF cardinality(ck) IS DISTINCT FROM cardinality(child_cols) OR cardinality(pk) IS DISTINCT FROM cardinality(parent_cols) THEN
    RAISE EXCEPTION 'Missing FK columns: % / %', child_name, parent_name;
  END IF;
  FOR existing IN SELECT conname,convalidated,confdeltype FROM pg_constraint
      WHERE contype='f' AND conrelid=child_oid AND confrelid=parent_oid AND conkey=ck AND confkey=pk
  LOOP
    IF existing.confdeltype NOT IN ('a','r') THEN RAISE EXCEPTION 'Review existing FK delete action: %.%', child_name, existing.conname; END IF;
    IF NOT existing.convalidated THEN EXECUTE format('ALTER TABLE %s VALIDATE CONSTRAINT %I',child_oid,existing.conname); END IF;
  END LOOP;
  IF FOUND THEN RETURN; END IF;
  EXECUTE format('ALTER TABLE %s ADD CONSTRAINT %I FOREIGN KEY (%s) REFERENCES %s (%s) ON UPDATE CASCADE ON DELETE RESTRICT',child_oid,fk_name,child_list,parent_oid,parent_list);
END $$;
SELECT pg_temp.toba_ensure_fk('players',ARRAY['character_id'],'characters',ARRAY['id'],'toba_erd_fk_01');
SELECT pg_temp.toba_ensure_fk('players',ARRAY['title_id'],'titles',ARRAY['id'],'toba_erd_fk_02');
SELECT pg_temp.toba_ensure_fk('player_sessions',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_03');
SELECT pg_temp.toba_ensure_fk('admin_sessions',ARRAY['admin_id'],'admins',ARRAY['id'],'toba_erd_fk_04');
SELECT pg_temp.toba_ensure_fk('location_facts',ARRAY['location_id'],'locations',ARRAY['id'],'toba_erd_fk_05');
SELECT pg_temp.toba_ensure_fk('location_questions',ARRAY['location_id'],'locations',ARRAY['id'],'toba_erd_fk_06');
SELECT pg_temp.toba_ensure_fk('location_question_options',ARRAY['question_id'],'location_questions',ARRAY['id'],'toba_erd_fk_07');
SELECT pg_temp.toba_ensure_fk('player_location_progresses',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_08');
SELECT pg_temp.toba_ensure_fk('player_location_progresses',ARRAY['location_id'],'locations',ARRAY['id'],'toba_erd_fk_09');
SELECT pg_temp.toba_ensure_fk('trivia_questions',ARRAY['category_id'],'trivia_categories',ARRAY['id'],'toba_erd_fk_10');
SELECT pg_temp.toba_ensure_fk('trivia_question_options',ARRAY['question_id'],'trivia_questions',ARRAY['id'],'toba_erd_fk_11');
SELECT pg_temp.toba_ensure_fk('player_trivia_histories',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_12');
SELECT pg_temp.toba_ensure_fk('player_trivia_histories',ARRAY['category_id'],'trivia_categories',ARRAY['id'],'toba_erd_fk_13');
SELECT pg_temp.toba_ensure_fk('player_trivia_answers',ARRAY['history_id'],'player_trivia_histories',ARRAY['id'],'toba_erd_fk_14');
SELECT pg_temp.toba_ensure_fk('player_trivia_answers',ARRAY['question_id'],'trivia_questions',ARRAY['id'],'toba_erd_fk_15');
SELECT pg_temp.toba_ensure_fk('battle_question_options',ARRAY['question_id'],'battle_questions',ARRAY['id'],'toba_erd_fk_16');
SELECT pg_temp.toba_ensure_fk('battle_rooms',ARRAY['host_player_id'],'players',ARRAY['id'],'toba_erd_fk_17');
SELECT pg_temp.toba_ensure_fk('battle_rooms',ARRAY['guest_player_id'],'players',ARRAY['id'],'toba_erd_fk_18');
SELECT pg_temp.toba_ensure_fk('battle_rooms',ARRAY['winner_player_id'],'players',ARRAY['id'],'toba_erd_fk_19');
SELECT pg_temp.toba_ensure_fk('battle_room_questions',ARRAY['room_id'],'battle_rooms',ARRAY['id'],'toba_erd_fk_20');
SELECT pg_temp.toba_ensure_fk('battle_room_questions',ARRAY['question_id'],'battle_questions',ARRAY['id'],'toba_erd_fk_21');
SELECT pg_temp.toba_ensure_fk('battle_answers',ARRAY['room_id'],'battle_rooms',ARRAY['id'],'toba_erd_fk_22');
SELECT pg_temp.toba_ensure_fk('battle_answers',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_23');
SELECT pg_temp.toba_ensure_fk('battle_answers',ARRAY['question_id'],'battle_questions',ARRAY['id'],'toba_erd_fk_24');
SELECT pg_temp.toba_ensure_fk('gallery_cards',ARRAY['location_id'],'locations',ARRAY['id'],'toba_erd_fk_25');
SELECT pg_temp.toba_ensure_fk('player_gallery_cards',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_26');
SELECT pg_temp.toba_ensure_fk('player_gallery_cards',ARRAY['gallery_card_id'],'gallery_cards',ARRAY['id'],'toba_erd_fk_27');
SELECT pg_temp.toba_ensure_fk('player_achievements',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_28');
SELECT pg_temp.toba_ensure_fk('player_achievements',ARRAY['achievement_id'],'achievements',ARRAY['id'],'toba_erd_fk_29');
SELECT pg_temp.toba_ensure_fk('player_challenge_progresses',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_30');
SELECT pg_temp.toba_ensure_fk('player_challenge_progresses',ARRAY['challenge_id'],'weekly_challenges',ARRAY['id'],'toba_erd_fk_31');
SELECT pg_temp.toba_ensure_fk('weekly_challenge_sessions',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_32');
SELECT pg_temp.toba_ensure_fk('weekly_challenge_sessions',ARRAY['challenge_id'],'weekly_challenges',ARRAY['id'],'toba_erd_fk_33');
SELECT pg_temp.toba_ensure_fk('quiz_sessions',ARRAY['player_id'],'players',ARRAY['id'],'toba_erd_fk_34');
SELECT pg_temp.toba_ensure_fk('locations',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_35');
SELECT pg_temp.toba_ensure_fk('locations',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_36');
SELECT pg_temp.toba_ensure_fk('location_questions',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_37');
SELECT pg_temp.toba_ensure_fk('location_questions',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_38');
SELECT pg_temp.toba_ensure_fk('trivia_categories',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_39');
SELECT pg_temp.toba_ensure_fk('trivia_categories',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_40');
SELECT pg_temp.toba_ensure_fk('trivia_questions',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_41');
SELECT pg_temp.toba_ensure_fk('trivia_questions',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_42');
SELECT pg_temp.toba_ensure_fk('battle_questions',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_43');
SELECT pg_temp.toba_ensure_fk('battle_questions',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_44');
SELECT pg_temp.toba_ensure_fk('gallery_cards',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_45');
SELECT pg_temp.toba_ensure_fk('gallery_cards',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_46');
SELECT pg_temp.toba_ensure_fk('achievements',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_47');
SELECT pg_temp.toba_ensure_fk('achievements',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_48');
SELECT pg_temp.toba_ensure_fk('weekly_challenges',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_49');
SELECT pg_temp.toba_ensure_fk('weekly_challenges',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_50');
SELECT pg_temp.toba_ensure_fk('location_facts',ARRAY['created_by'],'admins',ARRAY['id'],'toba_erd_fk_51');
SELECT pg_temp.toba_ensure_fk('game_settings',ARRAY['updated_by'],'admins',ARRAY['id'],'toba_erd_fk_52');
SELECT pg_temp.toba_ensure_fk('quiz_sessions',ARRAY['location_id'],'locations',ARRAY['id'],'toba_erd_fk_53');
SELECT pg_temp.toba_ensure_fk('quiz_sessions',ARRAY['category_id'],'trivia_categories',ARRAY['id'],'toba_erd_fk_54');
SELECT pg_temp.toba_ensure_fk('player_trivia_histories',ARRAY['quiz_session_id','player_id','category_id'],'quiz_sessions',ARRAY['id','player_id','category_id'],'toba_erd_fk_55');
SELECT pg_temp.toba_ensure_fk('player_challenge_progresses',ARRAY['challenge_session_id','player_id','challenge_id'],'weekly_challenge_sessions',ARRAY['id','player_id','challenge_id'],'toba_erd_fk_56');
SELECT pg_temp.toba_ensure_fk('player_trivia_answers',ARRAY['selected_option_id','question_id'],'trivia_question_options',ARRAY['id','question_id'],'toba_erd_fk_57');
SELECT pg_temp.toba_ensure_fk('battle_answers',ARRAY['selected_option_id','question_id'],'battle_question_options',ARRAY['id','question_id'],'toba_erd_fk_58');
SELECT pg_temp.toba_ensure_fk('battle_answers',ARRAY['room_id','question_id'],'battle_room_questions',ARRAY['room_id','question_id'],'toba_erd_fk_59');

-- CHECK constraints express conditional cardinality, not changes to rewards/game rules.
-- Drop/recreate only constraints owned by this package for deterministic re-run.
ALTER TABLE quiz_sessions DROP CONSTRAINT IF EXISTS toba_erd_quiz_target;
ALTER TABLE quiz_sessions ADD CONSTRAINT toba_erd_quiz_target CHECK (
  (game_mode='LOCATION' AND location_id IS NOT NULL AND category_id IS NULL AND location_id=target_id)
  OR (game_mode='TRIVIA' AND category_id IS NOT NULL AND location_id IS NULL AND category_id=target_id)
);
ALTER TABLE battle_rooms DROP CONSTRAINT IF EXISTS toba_erd_battle_players;
ALTER TABLE battle_rooms ADD CONSTRAINT toba_erd_battle_players CHECK (
  (guest_player_id IS NULL OR guest_player_id<>host_player_id)
  AND (winner_player_id IS NULL OR winner_player_id=host_player_id OR (guest_player_id IS NOT NULL AND winner_player_id=guest_player_id))
);
ALTER TABLE player_trivia_answers DROP CONSTRAINT IF EXISTS toba_erd_trivia_blank;
ALTER TABLE player_trivia_answers ADD CONSTRAINT toba_erd_trivia_blank CHECK (selected_option_id IS NOT NULL OR is_correct IS NOT TRUE);
ALTER TABLE battle_answers DROP CONSTRAINT IF EXISTS toba_erd_battle_blank;
ALTER TABLE battle_answers ADD CONSTRAINT toba_erd_battle_blank CHECK (selected_option_id IS NOT NULL OR is_correct IS NOT TRUE);
`
