#!/bin/bash
# train_klein.sh <name> <toml> <epochs> <dim> <alpha> <lr> [extra args]
# Caches latents + text, then trains a Klein 4B base LoRA. Saves a resumable state every epoch and, if the trainer
# dies (this machine sometimes hits general protection faults), resumes from the newest state, up to 6 times.
N=$1; T=$2; E=$3; D=$4; A=$5; LR=$6; shift 6
M=~/comfyui/ComfyUI/models
O=~/lora-training/out/$N
export HSA_OVERRIDE_GFX_VERSION=11.0.0
cd ~/lora-training/musubi-tuner
venv/bin/python src/musubi_tuner/flux_2_cache_latents.py --dataset_config $T --vae $M/vae/flux2-vae.safetensors --model_version klein-base-4b --skip_existing || exit 1
venv/bin/python src/musubi_tuner/flux_2_cache_text_encoder_outputs.py --dataset_config $T --text_encoder $M/text_encoders/qwen_3_4b.safetensors --batch_size 8 --model_version klein-base-4b --skip_existing || exit 1
for try in 1 2 3 4 5 6 7; do
  R=$(ls -d $O/*-state 2>/dev/null | sort | tail -1)
  RES=(); [ -n "$R" ] && RES=(--resume "$R") && echo "=== resuming from $R"
  venv/bin/accelerate launch --num_cpu_threads_per_process 1 --mixed_precision bf16 src/musubi_tuner/flux_2_train_network.py \
    --model_version klein-base-4b --dit $M/diffusion_models/flux-2-klein-base-4b.safetensors --vae $M/vae/flux2-vae.safetensors \
    --text_encoder $M/text_encoders/qwen_3_4b.safetensors --dataset_config $T --sdpa --mixed_precision bf16 \
    --timestep_sampling flux2_shift --weighting_scheme none --optimizer_type adamw --learning_rate $LR --gradient_checkpointing \
    --max_data_loader_n_workers 2 --network_module networks.lora_flux_2 \
    --network_dim $D --network_alpha $A --max_train_epochs $E --save_every_n_epochs 1 --save_state --save_last_n_epochs_state 2 \
    --seed 42 --output_dir $O --output_name $N "${RES[@]}" "$@" && { echo "=== done"; exit 0; }
  echo "=== trainer died (try $try)"; sleep 20
done
exit 1
