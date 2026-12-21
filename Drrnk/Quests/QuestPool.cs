using Drrnk.Server;

namespace Drrnk.Quests;

// Placeholder quests for the prototype, about 20 per preset. The developer's quest sheet replaces them later.
// General party tasks with a photo as proof; drinking is never required.
// The order of these lists matters: every phone must build the same pool, so don't sort or filter them on the phone.
public static class QuestPool
{
	private static readonly string[] Normal =
	[
		"Take a group photo where everyone makes their best surprised face.",
		"Find someone wearing your favourite colour and take a photo together.",
		"Take a selfie with the host.",
		"Build a tiny tower out of things on the table and photograph it.",
		"Get three people to do the same dance pose for a photo.",
		"Take a photo of the funniest hat or headwear you can find (or make one).",
		"Recreate a famous movie poster with whoever is nearby.",
		"Photograph two people with matching shoes, socks or shirts.",
		"Take a photo of someone mid-laugh.",
		"Make a heart shape with someone's hands and photograph it.",
		"Take a selfie with the oldest person at the party.",
		"Find something shaped like a letter of your name and photograph it.",
		"Take a photo of the best snack at the party.",
		"Get someone to teach you a secret handshake and photograph the finish.",
		"Take a photo of the party from the strangest angle you can.",
		"Strike a superhero pose with someone you met tonight.",
		"Take a photo of a group toast (any drink, water counts).",
		"Photograph someone doing their best impression of a statue.",
		"Take a selfie with three people who aren't looking at the camera.",
		"Make a tiny sculpture from napkins and photograph it.",
	];

	private static readonly string[] Friendly =
	[
		"Take a photo with someone you've known the longest.",
		"Give someone a compliment and take a selfie with them after.",
		"Take a group photo where everyone is smiling.",
		"Photograph the prettiest thing in the room.",
		"Take a photo of two friends hugging.",
		"Draw a quick doodle of someone and photograph it next to them.",
		"Find someone with the same birthday month and take a photo together.",
		"Take a photo of everyone's hands in a circle.",
		"Photograph the cosiest spot at the party.",
		"Take a selfie with someone and both make the same face.",
		"Write a nice note for the host and photograph it.",
		"Take a photo of a pet, a plant or a stuffed animal at the party.",
		"Get a group to form the first letter of the host's name.",
		"Take a photo of someone showing their favourite thing on their phone.",
		"Photograph three things that are the same colour.",
		"Take a photo of the best outfit at the party (ask first).",
		"Make a paper airplane and photograph its pilot.",
		"Take a photo where everyone gives a thumbs up.",
		"Photograph a high five at exactly the right moment.",
		"Take a selfie with someone who made you laugh tonight.",
	];

	private static readonly string[] Wild =
	[
		"Take a photo of the most dramatic slow-motion fall you can stage (safely).",
		"Get five people into one photo frame in the smallest space.",
		"Recreate an album cover with props you find at the party.",
		"Take a photo of someone wearing three hats at once.",
		"Swap jackets or hats with someone and photograph the result.",
		"Stage a fake fashion shoot with someone as the model.",
		"Take a photo of a human pyramid (keep it low and safe).",
		"Recreate a classic painting with people at the party.",
		"Photograph someone doing their best air guitar solo.",
		"Take a photo of a dramatic fake proposal.",
		"Get someone to wear sunglasses indoors and pose like a celebrity.",
		"Stage a wanted poster with someone and photograph it.",
		"Take a photo of the loudest person at the party mid-sentence.",
		"Make a mustache out of anything and wear it for a photo.",
		"Photograph a dance-off between two people.",
		"Take a group photo where everyone is jumping.",
		"Stage a crime scene with snacks and photograph the evidence.",
		"Take a photo of someone who agreed to let you style their hair.",
		"Get a stranger at the party to pose as your bodyguard.",
		"Take a photo where everyone pretends the floor is lava.",
	];

	// The quests a party picks from: the preset's quests, plus the host's custom quests when "Use custom quests" is on,
	// or only the custom quests with the Custom preset. Duplicates are removed so nobody gets the same quest twice.
	public static IReadOnlyList<string> For(PartySettings settings, IReadOnlyList<string> customQuests)
	{
		string[] preset = settings.Preset switch
		{
			Preset.Friendly => Friendly,
			Preset.Wild => Wild,
			Preset.Custom => [],
			_ => Normal,
		};
		var pool = settings.UseCustomQuests ? preset.Concat(customQuests) : preset;
		return pool.Distinct().ToList();
	}
}
