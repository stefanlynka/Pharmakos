#!/usr/bin/env bash
# Train a Hecatomb style LoRA for Flux-dev with kohya sd-scripts (~/lora-training/sd-scripts).
#
#   Tools/Art/lora/train.sh <name> <work dir> [epochs]
#   Tools/Art/lora/train.sh hcmb_v0 Claude/Art/lora/v0 10
#
# Build the dataset first with make_dataset.py (it writes <work>/dataset/<repeats>_<trigger>/).
# Every SAVE_EVERY epochs is saved to ComfyUI's loras/Pharmakos/<name>-0000NN.safetensors and the
# last as <name>.safetensors: compare them on the same seeds, the best is often not the last.
# Env overrides: DIM, ALPHA, LR, RES, SAVE_EVERY, SWAP (blocks to swap to RAM; 0 = none),
# EXTRA (more sd-scripts flags, e.g. EXTRA="--max_train_steps 20" for a smoke test).
#
# Base files: Flux-dev fp8 and T5 fp8 in ~/lora-training/models/flux (kohya can't read GGUF),
# clip_l and the VAE from ComfyUI. ComfyUI is asked to free its VRAM first.
set -euo pipefail
NAME="${1:?name}"
WORK="$(realpath "${2:?work dir}")"
EPOCHS="${3:-10}"
KOHYA="${KOHYA:-$HOME/lora-training/sd-scripts}"
M="$HOME/lora-training/models/flux"
C="$HOME/comfyui/ComfyUI/models"
OUT="${OUT:-$C/loras/Pharmakos}"
DIM="${DIM:-16}" ALPHA="${ALPHA:-16}" LR="${LR:-1e-4}" RES="${RES:-768}" SAVE_EVERY="${SAVE_EVERY:-2}" SWAP="${SWAP:-0}"
SUB="$(ls -d "$WORK"/dataset/*_*/ | head -1)"
REPEATS="$(basename "$SUB" | cut -d_ -f1)"
mkdir -p "$OUT" "$WORK/logs"
cat > "$WORK/dataset.toml" <<TOML
[general]
caption_extension = ".txt"
keep_tokens = 1
enable_bucket = true
bucket_no_upscale = true
min_bucket_reso = 384
max_bucket_reso = 1024

[[datasets]]
resolution = $RES
batch_size = 1

  [[datasets.subsets]]
  image_dir = "$SUB"
  num_repeats = $REPEATS
TOML

COMFY="${COMFY:-http://192.168.1.73:8188}"
curl -s -m 5 -X POST -H "Content-Type: application/json" -d '{"unload_models": true, "free_memory": true}' \
  "$COMFY/free" >/dev/null 2>&1 || true

swap=(); [ "$SWAP" != 0 ] && swap=(--blocks_to_swap "$SWAP")
cd "$KOHYA"
source venv/bin/activate
export HSA_OVERRIDE_GFX_VERSION=11.0.0
accelerate launch --num_cpu_threads_per_process 4 --mixed_precision bf16 flux_train_network.py \
  --pretrained_model_name_or_path "$M/flux1-dev-fp8-e4m3fn.safetensors" \
  --clip_l "$C/text_encoders/clip_l.safetensors" --t5xxl "$M/t5xxl_fp8_e4m3fn.safetensors" \
  --ae "$C/vae/flux1DevVAE_safetensors.safetensors" \
  --dataset_config "$WORK/dataset.toml" \
  --output_dir "$OUT" --output_name "$NAME" --save_model_as safetensors \
  --network_module networks.lora_flux --network_dim "$DIM" --network_alpha "$ALPHA" --network_train_unet_only \
  --optimizer_type AdamW --learning_rate "$LR" --lr_scheduler constant_with_warmup --lr_warmup_steps 20 \
  --max_train_epochs "$EPOCHS" --save_every_n_epochs "$SAVE_EVERY" \
  --mixed_precision bf16 --save_precision bf16 --fp8_base \
  --gradient_checkpointing --sdpa \
  --cache_latents --cache_latents_to_disk \
  --cache_text_encoder_outputs --cache_text_encoder_outputs_to_disk \
  --timestep_sampling shift --discrete_flow_shift 3.1582 --model_prediction_type raw --guidance_scale 1.0 \
  --max_data_loader_n_workers 1 --seed 42 \
  --logging_dir "$WORK/logs" "${swap[@]}" ${EXTRA:-} \
  2>&1 | tee "$WORK/train_$NAME.log"
