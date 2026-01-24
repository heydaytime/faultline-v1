# NOTE: We are moving away from Ollama

From now on we will be using gguf models with llama-server.

In prod we cannot ship ollama anyway! So better think ahead now.

models/ will contain the gguf models
bin/{windows_x64, macos_arm64} will contain the llama-server binaries for each platform


LD_LIBRARY_PATH=/run/opengl-driver/lib:/run/opengl-driver-32/lib:${LD_LIBRARY_PATH:-} \
./stable-diffusion.cpp/bin/linux_x64/sd-cli \
  --model models/sd3.5_medium-Q4_1.gguf \
  --clip_g models/clip_g.safetensors \
  --clip_l models/clip_l.safetensors \
  --t5xxl models/t5xxl_fp8_e4m3fn.safetensors \
  --vae models/diffusion_pytorch_model.safetensors \
  --mmap \
  --prompt "cinematic photo of a jagged fault line splitting a desert valley at sunrise, dramatic shadows, ultra-detailed, 35mm lens, high contrast" \
  --width 256 --height 256 \
  --steps 30 \
  --cfg-scale 5.0 \
  --seed 42 \                                            
  --output ./output.png
