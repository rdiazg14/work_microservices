CREATE TABLE IF NOT EXISTS votes (
    id VARCHAR(255) PRIMARY KEY,
    vote VARCHAR(255) NOT NULL
);

INSERT INTO votes (id, vote)
VALUES
    ('initial-voter-000001', 'a'),
    ('initial-voter-000002', 'b')
ON CONFLICT (id) DO NOTHING;
