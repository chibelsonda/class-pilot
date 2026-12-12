# Realistic synthetic schedule fixture

The local development school (`ZNHS`) includes a synthetic junior-high schedule used for UI and solver testing. It is not production curriculum data.

- Grades 7–10 each have three parallel sections (A, B, and C). Each section has English, Filipino, Mathematics, Science, Araling Panlipunan, Edukasyon sa Pagpapakatao, Music, Arts, Physical Education, Health, and Technology and Livelihood Education.
- The weekly pattern is 29 one-hour instructional meetings per section: four each for English, Filipino, Mathematics, Science, and TLE; three for Araling Panlipunan; two for EsP; and one each for Music, Arts, PE, and Health.
- Instruction runs Monday–Friday from 07:00–12:00 and 13:00–17:00, with 12:00–13:00 reserved for lunch.
- Science uses science laboratories, TLE uses TLE laboratories, Music/PE use activity halls, and the remaining subjects use regular classrooms.
- The expanded fixture contains 12 sections, 132 active teaching assignments, and 348 scheduled meetings. Use the fixture to exercise teacher, section, room, capacity, and workload constraints. For an authenticated draft, use the server generation workflow with a configured worker.

The fixture is deliberately synthetic and should be regenerated or reset when testing. Published or real school schedules must come from an authorized school configuration and pass the backend readiness and conflict validation workflow.
