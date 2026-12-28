namespace Pond {
    // Everything there is to read in the house, in the order of House.Notes.
    // Text reaches the page through the game's own lettering, so keep to plain ASCII.
    public static class Lore {
        public struct Page {public string title,body,sign;}
        static Page P(string title,string body,string sign="")=>new Page{title=title,body=body,sign=sign};
        public static readonly Page[] Pages={
            P("House rules",
                "Boots off. Hats on their own pegs.\n"+
                "Nobody feeds Thimble twice, whatever Thimble says.\n"+
                "The clock stops when everyone is home. Do not mend it. I went to a great deal of trouble to break it that way.\n"+
                "Three pegs, three hats. If a peg is empty, leave the door on the latch.",
                "Gran Nettle"),
            P("The plan, ninth draft",
                "1.  Wait for it to come low over the clearing.\n"+
                "2.  Two ropes, one each side. Pull together. TOGETHER, Tansy.\n"+
                "3.  Into Gran's bucket. Water first, then moon.\n"+
                "4.  Hold it for five minutes and twenty seconds, until the binding takes.\n"+
                "5.  Apologize to everybody.",
                "Sorrel"),
            P("From the lake cottages",
                "To the house on the hill,\n"+
                "We have counted the full moons since spring. Each one rises a little smaller than the last. The ferryman measures it with his thumb.\n"+
                "We light our windows every night now, in case it is lost and looking for somewhere to land.\n"+
                "If you know anything, please write.",
                "Eleven households, and the ferryman"),
            P("Written behind a portrait",
                "Me at nineteen, with the bucket, the morning after.\n"+
                "Everyone asks how I caught the moon. Nobody asks how I got it to leave. It had to be coaxed. It had been so tired, and the water was warm.",
                "N."),
            P("Turnip, one",
                "Grows only where moonwater was spilled, so there is only ever one. Pull it by its crown and speak kindly.\n"+
                "Do not boil it. Do not slice it. Bring it to the bucket whole and it will hold off a forest for as long as a kettle takes.\n"+
                "Serves everyone.",
                "Kitchen book, page 1 of 1"),
            P("Spirits of our forest",
                "ACORNS gnaw. They have no other hobbies.\n"+
                "TOADSTOOLS hold a grudge, then hold their breath. Stand well back.\n"+
                "SONGBIRDS carried our post for years. Lately they return it from a height.\n"+
                "THE STUMP is only knocking. It was a door once, for something, and it would like to know where the rest of it went.",
                "A field guide, much corrected"),
            P("Notice to clockmakers",
                "The pendulum hangs from a splinter of moonlight. It swings for the night outside, not the hour in here.\n"+
                "With the whole house in, the night has nobody to happen to, so it waits.\n"+
                "Leave one witch out in it and it carries on, as it should. Somebody has to be there.",
                "Pasted to the wall beside the clock"),
            P("Label on a jar of dust",
                "WITCHSTONE is not a stone. It is moonlight that fell and was never picked up.\n"+
                "It sinks. It sets. Three floors down it has been waiting so long that it has gone hot.\n"+
                "This is where the moon has been going, a crumb at a time. Dig gently. We are only giving it back.",
                "Gran's hand"),
            P("Tansy's diary",
                "Hazel says a stolen thing is stolen, even for its own good. She said it to the soup so she would not have to say it to us.\n"+
                "Then she took her acorn wand and went to tell the trees.\n"+
                "We have kept her bed made. If she comes up the lane tonight I do not know which side of the gate I want her on."),
            P("On the third pillow",
                "Sorrel, Tansy,\n"+
                "The forest is not wicked. It is frightened of the dark, and you are about to put out the light.\n"+
                "I will stand with it, and I will send every acorn I have. If you are right, hold on until morning. If I am right, I will help you mop.\n"+
                "Feed Thimble.",
                "Hazel"),
            P("Bill of sale, one bucket",
                "Sixteen staves of oak, cut from the oldest tree in the forest, with its permission.\n"+
                "Price: that it be told what the bucket was for.\n"+
                "Below, in another hand: I kept meaning to. Then it was forty years. Then there was only the stump, and I had not the courage.",
                "Paid in part"),
            P("For whoever pulled the crooked book",
                "So you have found it getting smaller too.\n"+
                "The bucket is not a cage. It is a sickbed. Steep the moon in its own lost light until it is round again, and do not let the forest tip it out early. They mean well.\n"+
                "Then comes the hard part. In the morning, when it is bright and whole and yours, open your hands.\n"+
                "I am proud of all three of you.",
                "Gran")
        };
        public const int All=(1<<12)-1;
    }
}
