using UnityEngine;

// NEW SCRIPT: short facts about Kun Lbokator and Angkor, shown on the start menu and the game over screen.
// To add a fact, add one more line to the list.
public static class LoreFacts
{
    public static readonly string[] English =
    {
        "Kun Lbokator is an ancient Khmer martial art. In 2022 UNESCO listed it as Intangible Cultural Heritage of Humanity.",
        "\"Lbokator\" is often explained as \"pounding a lion\": bok means to pound and tor means lion.",
        "Stone carvings of fighters on the walls of the Bayon temple are often linked to Lbokator.",
        "Lbokator fighters tie a krama around the waist. Its colour shows their rank, like a belt.",
        "Lbokator uses elbows, knees, hands and feet, and many moves are inspired by animals such as the crane, horse and elephant.",
        "Grandmaster San Kim Sean helped bring Lbokator back after it was almost lost during the Khmer Rouge years.",
        "Angkor Wat was built in the 12th century under King Suryavarman II. It is the largest religious monument in the world.",
        "The Bayon temple is famous for its many giant smiling stone faces.",
        "Angkor Wat is shown on the national flag of Cambodia.",
        "The naga, a many-headed serpent, guards the bridges and causeways of Angkor's temples.",
        // Added (2026-12-25): more Lbokator facts (sources: UNESCO Intangible Heritage listing, 2023 SEA Games)
        "Kun Bokator was a sport at the 2023 SEA Games, which Cambodia hosted.",
        "Lbokator is not only about fighting: it also teaches non-violence and respect for nature.",
        "Lbokator is still performed at festivals and as an offering to local spirits."
    };

    public static int RandomIndex()
    {
        return Random.Range(0, English.Length);
    }
}
