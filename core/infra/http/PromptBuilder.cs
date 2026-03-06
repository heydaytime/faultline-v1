using System.Collections.Generic;

public class PromptBuilder
{
	private readonly System.Text.StringBuilder _sb = new();
	private bool _started = false;

	private void AppendTurn(string role, string content, bool closeWithEot)
	{
		if (!_started)
		{
			_sb.Append("<|begin_of_text|>");
			_started = true;
		}

		_sb.Append($"<|start_header_id|>{role}<|end_header_id|>\n\n");
		_sb.Append(content);

		if (closeWithEot)
			_sb.Append("<|eot_id|>");
	}

	public PromptBuilder System(string content)
	{
		AppendTurn("system", content, closeWithEot: true);
		return this;
	}

	public PromptBuilder User(string content)
	{
		AppendTurn("user", content, closeWithEot: true);
		return this;
	}

	public PromptBuilder Assistant(string content)
	{
		AppendTurn("assistant", content, closeWithEot: true);
		return this;
	}

	public PromptBuilder AssistantTurn()
	{
		AppendTurn("assistant", "", closeWithEot: false);
		return this;
	}

	public PromptBuilder History(IEnumerable<DialogueMessage> messages)
	{
		if (messages is null)
			return this;

		foreach (var message in messages)
		{
			if (message.Speaker == "Player")
				User(message.Message);
			else
				Assistant(message.Message);
		}
		return this;
	}

	public string Build() => _sb.ToString();
}
