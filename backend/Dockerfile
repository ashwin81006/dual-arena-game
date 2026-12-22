FROM node:20-alpine

WORKDIR /app

COPY package*.json ./
RUN npm ci --omit=dev

COPY . .

ENV NODE_ENV=production
ENV PORT=7860

RUN chown -R 1000:1000 /app
USER 1000

EXPOSE 7860

CMD ["node", "server.js"]
