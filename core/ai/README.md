# NOTE: We are moving away from Ollama

From now on we will be using gguf models with llama-server.

In prod we cannot ship ollama anyway! So better think ahead now.

models/ will contain the gguf models
bin/{windows_x64, macos_arm64} will contain the llama-server binaries for each platform
