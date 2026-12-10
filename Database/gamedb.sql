-- 데이터베이스 생성
CREATE DATABASE IF NOT EXISTS gamedb
DEFAULT  CHARACTER SET utf8mb4;

-- 사용할 데이터베이스 선택
USE gamedb;

-- ==================== 테이블 생성 ====================
CREATE TABLE player(
	player_id  INT NOT NULL AUTO_INCREMENT
    ,player_name VARCHAR(20) NOT NULL
    ,join_date DATE
    
    ,PRIMARY KEY(player_id)
    ,UNIQUE(player_name)
);



CREATE TABLE game(
	game_id INT NOT NULL AUTO_INCREMENT
    ,game_name VARCHAR(30) NOT NULL
    ,game_type VARCHAR(20)
    
    ,PRIMARY KEY(game_id)
);

CREATE TABLE game_result(
	result_id INT NOT NULL AUTO_INCREMENT
    ,player_id INT NOT NULL
    ,game_id INT NOT NULL
    ,game_score INT NOT NULL
    ,play_time TIME NOT NULL
    
    ,PRIMARY KEY(result_id)
    
    ,FOREIGN KEY(player_id)
		REFERENCES player(player_id)
	,FOREIGN KEY(player_id)
		REFERENCES game(game_id)
	
    ,UNIQUE(result_id, game_id)
    
    ,CHECK(game_score >= 0)
);

CREATE TABLE game_ranking (
	rank_id INT NOT NULL AUTO_INCREMENT
    ,game_id INT NOT NULL
    ,result_id INT NOT NULL
    ,rank_position INT NOT NULL
    
    ,PRIMARY KEY(rank_id)
    
    ,FOREIGN KEY(game_id)
		REFERENCES game(game_id)
	,FOREIGN KEY(result_id, game_id)
		REFERENCES game_result(result_id, game_id)
        
	,UNIQUE(result_id)
    ,UNIQUE(game_id, rank_position)
    
    ,CHECK(rank_position BETWEEN 1 AND 5)
);
SHOW TABLES;

-- ==================================================
-- ==================== 데이터 삽입 ====================
INSERT INTO game(
	game_id
	,game_name
    ,game_type
)
VALUES(
	1
    ,'사과게임'
    ,'퍼즐'
);
SELECT * FROM game;

-- ==================================================
-- ==================== 프로시저 ======================
USE gamedb;

DELIMITER $$

CREATE PROCEDURE refresh_game_ranking(
    IN target_game_id INT
)
BEGIN

    -- 기존 랭킹 삭제
    DELETE FROM game_ranking
    WHERE game_id = target_game_id;

    -- 새로운 상위 5명 랭킹 등록
    INSERT INTO game_ranking (
        game_id
        ,result_id
        ,rank_position
    )
    SELECT
        ranked.game_id
        ,ranked.result_id
        ,ranked.rank_position
    FROM (
        SELECT
            best.game_id
			,best.result_id
            
			,ROW_NUMBER() OVER (
                ORDER BY
                    best.game_score DESC
                    ,best.play_time ASC
                    ,best.result_id ASC
            ) AS rank_position

        FROM (
            SELECT
                result_id
				,player_id
				,game_id
				,game_score
				,play_time
				
                ,ROW_NUMBER() OVER (
                    PARTITION BY player_id
                    ORDER BY
                        game_score DESC
                        ,play_time ASC
                        ,result_id ASC
                ) AS player_best

            FROM game_result
            WHERE game_id = target_game_id

        ) AS best

        WHERE best.player_best = 1

    ) AS ranked

    WHERE ranked.rank_position <= 5;

END$$

DELIMITER ;

-- ==================================================
-- ==================== 트리거 ====================
DELIMITER $$

CREATE TRIGGER trg_update_game_ranking

AFTER INSERT ON game_result
FOR EACH ROW

BEGIN
	CALL refresh_game_ranking(NEW.game_id);
    
END$$
DELIMITER ;

-- ==================================================
-- ==================== INNER JOIN 랭킹 조회문 ====================
SELECT
    gr.rank_position
    ,p.player_name
    ,g.game_name
    ,r.game_score
    ,r.play_time

FROM game_ranking AS gr

INNER JOIN game_result AS r
    ON gr.result_id = r.result_id
    AND gr.game_id = r.game_id

INNER JOIN player AS p
    ON r.player_id = p.player_id

INNER JOIN game AS g
    ON r.game_id = g.game_id

WHERE g.game_id = 1

ORDER BY gr.rank_position ASC

LIMIT 5;
-- ==================================================
-- ==================== 자동 갱신 테스트 ====================
START TRANSACTION;

INSERT INTO player (player_name, join_date)
VALUES
    ('Player01', CURDATE()),
    ('Player02', CURDATE()),
    ('Player03', CURDATE()),
    ('Player04', CURDATE()),
    ('Player05', CURDATE()),
    ('Player06', CURDATE());

INSERT INTO game_result (
    player_id,
    game_id,
    game_score,
    play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player01'),
    1, 100, '00:02:00'
);

INSERT INTO game_result (
    player_id, game_id, game_score, play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player02'),
    1, 95, '00:02:00'
);

INSERT INTO game_result (
    player_id, game_id, game_score, play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player03'),
    1, 80, '00:02:00'
);

INSERT INTO game_result (
    player_id, game_id, game_score, play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player04'),
    1, 90, '00:02:00'
);

INSERT INTO game_result (
    player_id, game_id, game_score, play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player05'),
    1, 110, '00:02:00'
);

INSERT INTO game_result (
    player_id, game_id, game_score, play_time
)
VALUES (
    (SELECT player_id FROM player
     WHERE player_name = 'Player06'),
    1, 75, '00:02:00'
);

ROLLBACK;